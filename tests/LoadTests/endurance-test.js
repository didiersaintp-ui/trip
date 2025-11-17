import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate, Trend } from 'k6/metrics';

const errorRate = new Rate('errors');
const responseTimes = new Trend('response_times');

// Endurance test - 24 hours at constant load
export const options = {
  stages: [
    { duration: '5m', target: 100 },      // Ramp up
    { duration: '24h', target: 100 },     // Stay at 100 users for 24 hours
    { duration: '5m', target: 0 },        // Ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.01'],
    errors: ['rate<0.01'],
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';

export default function () {
  const endpoints = [
    '/api/v1/routing/search',
    '/api/v1/geocoding/search',
    '/api/v1/realtime/vehicle-positions',
    '/api/v1/bookings',
  ];

  const endpoint = endpoints[Math.floor(Math.random() * endpoints.length)];
  const res = http.get(`${BASE_URL}${endpoint}`);

  responseTimes.add(res.timings.duration);

  check(res, {
    'status is 200': (r) => r.status === 200,
    'no memory leaks': (r) => r.headers['X-Memory-Usage'] < 1000000000, // < 1GB
  }) || errorRate.add(1);

  sleep(5);
}
