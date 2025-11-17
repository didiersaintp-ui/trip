import http from 'k6/http';
import { check, sleep, group } from 'k6';
import { Rate, Trend, Counter } from 'k6/metrics';
import { randomString, randomIntBetween } from 'https://jslib.k6.io/k6-utils/1.2.0/index.js';

// Custom metrics
const errorRate = new Rate('errors');
const bookingDuration = new Trend('booking_duration');
const searchDuration = new Trend('search_duration');
const paymentDuration = new Trend('payment_duration');
const bookingCounter = new Counter('bookings_created');

// Test configuration
export const options = {
  stages: [
    { duration: '2m', target: 50 },   // Ramp up to 50 users
    { duration: '5m', target: 50 },   // Stay at 50 users
    { duration: '2m', target: 100 },  // Ramp up to 100 users
    { duration: '5m', target: 100 },  // Stay at 100 users
    { duration: '2m', target: 200 },  // Spike to 200 users
    { duration: '5m', target: 200 },  // Stay at 200 users
    { duration: '5m', target: 0 },    // Ramp down to 0 users
  ],
  thresholds: {
    http_req_duration: ['p(95)<500', 'p(99)<1000'], // 95% < 500ms, 99% < 1000ms
    http_req_failed: ['rate<0.01'],                  // Less than 1% errors
    errors: ['rate<0.01'],
    booking_duration: ['p(95)<3000'],                // 95% of bookings < 3s
    search_duration: ['p(95)<1000'],                 // 95% of searches < 1s
    payment_duration: ['p(95)<2000'],                // 95% of payments < 2s
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';

// Test data
const origins = [
  { name: 'Gare de Lyon', lat: 48.8447, lon: 2.3736 },
  { name: 'Châtelet', lat: 48.8584, lon: 2.3475 },
  { name: 'Gare du Nord', lat: 48.8809, lon: 2.3553 },
  { name: 'Saint-Lazare', lat: 48.8757, lon: 2.3253 },
];

const destinations = [
  { name: 'La Défense', lat: 48.8921, lon: 2.2381 },
  { name: 'Versailles', lat: 48.8014, lon: 2.1301 },
  { name: 'Aéroport CDG', lat: 49.0097, lon: 2.5479 },
  { name: 'Disneyland', lat: 48.8674, lon: 2.7843 },
];

// Helper functions
function generateTestUser() {
  return {
    email: `test-${randomString(10)}@example.com`,
    password: 'TestPassword123!',
    firstName: `User${randomIntBetween(1, 10000)}`,
    lastName: `Test${randomIntBetween(1, 10000)}`,
    dateOfBirth: '1990-01-01',
  };
}

function login(email, password) {
  const loginRes = http.post(`${BASE_URL}/api/v1/auth/login`, JSON.stringify({
    email: email,
    password: password,
  }), {
    headers: { 'Content-Type': 'application/json' },
  });

  check(loginRes, {
    'login successful': (r) => r.status === 200,
    'token received': (r) => r.json('accessToken') !== undefined,
  }) || errorRate.add(1);

  return loginRes.json('accessToken');
}

export function setup() {
  // Create test users for the load test
  const users = [];
  for (let i = 0; i < 10; i++) {
    const user = generateTestUser();
    const registerRes = http.post(`${BASE_URL}/api/v1/auth/register`, JSON.stringify(user), {
      headers: { 'Content-Type': 'application/json' },
    });

    if (registerRes.status === 201) {
      users.push(user);
    }
  }
  return { users };
}

export default function (data) {
  // Select a random user
  const user = data.users[randomIntBetween(0, data.users.length - 1)];
  let token;

  group('Authentication', () => {
    token = login(user.email, user.password);
    sleep(1);
  });

  const headers = {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${token}`,
  };

  group('Search Itinerary', () => {
    const origin = origins[randomIntBetween(0, origins.length - 1)];
    const destination = destinations[randomIntBetween(0, destinations.length - 1)];

    const searchStart = Date.now();
    const searchRes = http.post(`${BASE_URL}/api/v1/routing/search`, JSON.stringify({
      origin: {
        latitude: origin.lat,
        longitude: origin.lon,
      },
      destination: {
        latitude: destination.lat,
        longitude: destination.lon,
      },
      departureTime: new Date(Date.now() + 3600000).toISOString(),
      preferences: {
        optimizeFor: 'fastest',
        maxTransfers: 2,
      },
    }), { headers });

    const searchEnd = Date.now();
    searchDuration.add(searchEnd - searchStart);

    const searchSuccess = check(searchRes, {
      'search successful': (r) => r.status === 200,
      'itineraries returned': (r) => r.json('itineraries').length > 0,
    });

    if (!searchSuccess) {
      errorRate.add(1);
      return;
    }

    const itineraries = searchRes.json('itineraries');
    const selectedItinerary = itineraries[0];

    sleep(2);

    group('Create Booking', () => {
      const bookingStart = Date.now();
      const bookingRes = http.post(`${BASE_URL}/api/v1/bookings`, JSON.stringify({
        itineraryId: selectedItinerary.id,
        passengers: [
          {
            firstName: user.firstName,
            lastName: user.lastName,
            dateOfBirth: user.dateOfBirth,
            passengerType: 'Adult',
            documentNumber: `DOC${randomIntBetween(100000, 999999)}`,
          },
        ],
        preferredPaymentMethod: 'CreditCard',
      }), { headers });

      const bookingEnd = Date.now();
      bookingDuration.add(bookingEnd - bookingStart);

      const bookingSuccess = check(bookingRes, {
        'booking created': (r) => r.status === 201,
        'booking ID returned': (r) => r.json('id') !== undefined,
      });

      if (!bookingSuccess) {
        errorRate.add(1);
        return;
      }

      const booking = bookingRes.json();
      bookingCounter.add(1);

      sleep(1);

      group('Process Payment', () => {
        const paymentStart = Date.now();
        const paymentRes = http.post(`${BASE_URL}/api/v1/bookings/${booking.id}/confirm`, JSON.stringify({
          paymentIntentId: `pi_test_${randomString(24)}`,
        }), { headers });

        const paymentEnd = Date.now();
        paymentDuration.add(paymentEnd - paymentStart);

        check(paymentRes, {
          'payment successful': (r) => r.status === 200,
          'booking confirmed': (r) => r.json('status') === 'Confirmed',
        }) || errorRate.add(1);

        sleep(1);

        group('Get Ticket', () => {
          const ticketRes = http.get(`${BASE_URL}/api/v1/bookings/${booking.id}/ticket`, { headers });

          check(ticketRes, {
            'ticket retrieved': (r) => r.status === 200,
            'QR code present': (r) => r.json('qrCode') !== undefined,
          }) || errorRate.add(1);
        });
      });
    });
  });

  sleep(randomIntBetween(1, 3));
}

export function teardown(data) {
  // Cleanup test data if needed
  console.log('Load test completed');
}
