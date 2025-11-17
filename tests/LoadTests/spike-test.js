import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate } from 'k6/metrics';

const errorRate = new Rate('errors');

// Spike test configuration - sudden traffic spike
export const options = {
  stages: [
    { duration: '1m', target: 10 },    // Normal load
    { duration: '30s', target: 1000 }, // Sudden spike to 1000 users
    { duration: '3m', target: 1000 },  // Stay at spike
    { duration: '30s', target: 10 },   // Quick drop
    { duration: '1m', target: 10 },    // Recovery period
  ],
  thresholds: {
    http_req_duration: ['p(95)<1000'],
    http_req_failed: ['rate<0.05'], // Allow 5% errors during spike
    errors: ['rate<0.05'],
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';

export default function () {
  const searchRes = http.get(`${BASE_URL}/api/v1/routing/search?origin=48.8566,2.3522&destination=48.8606,2.3376`);

  check(searchRes, {
    'status is 200': (r) => r.status === 200,
    'response time < 1s': (r) => r.timings.duration < 1000,
  }) || errorRate.add(1);

  sleep(1);
}
