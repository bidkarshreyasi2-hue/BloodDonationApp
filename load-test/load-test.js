import http from 'k6/http';
import { check, group, sleep } from 'k6';

export const options = {
  vus: 50,
  duration: '1m',
  thresholds: {
    http_req_failed: ['rate<0.05'], // Allow under 5% errors
    http_req_duration: ['p(95)<500'], // 95% of responses should be below 500ms
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5000';

export function setup() {
  const loginPayload = JSON.stringify({
    email: 'admin1@blood.org',
    password: 'admin123',
  });

  const params = {
    headers: {
      'Content-Type': 'application/json',
    },
  };

  const res = http.post(`${BASE_URL}/api/v1/auth/login`, loginPayload, params);
  check(res, {
    'Admin login succeeded (200)': (r) => r.status === 200,
  });

  let token = '';
  try {
    const json = res.json();
    token = json.accessToken || json.token || '';
  } catch (e) {
    console.error('Failed to parse auth token response:', res.body);
  }

  return { token: token };
}

export default function (data) {
  // 1. GET /Home/Index public stock page (cached in memory)
  group('1. Public Stock Page (GET /Home/Index)', function () {
    const res = http.get(`${BASE_URL}/Home/Index`);
    check(res, {
      'Home/Index status is 200': (r) => r.status === 200,
      'Home/Index page body received': (r) => r.body && r.body.length > 0,
    });
  });

  const authHeaders = {
    headers: {
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${data.token}`,
    },
  };

  // 2. GET /api/v1/requests with JWT
  group('2. Blood Requests API with JWT (GET /api/v1/requests)', function () {
    const res = http.get(`${BASE_URL}/api/v1/requests`, authHeaders);
    check(res, {
      'api/v1/requests status is 200 or 429 (rate-limited)': (r) => r.status === 200 || r.status === 429,
    });
  });

  // 3. Recommendation Endpoint (SQL pushdown + Top-20 ranking)
  group('3. Donor Recommendations (GET /api/v1/requests/1/recommendations)', function () {
    const res = http.get(`${BASE_URL}/api/v1/requests/1/recommendations`, authHeaders);
    check(res, {
      'recommendations status is 200, 404, or 429': (r) => r.status === 200 || r.status === 404 || r.status === 429,
    });
  });

  sleep(1);
}
