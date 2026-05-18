// k6 load profile for the Soma API hot path: login → list students.
//
// Usage:
//   k6 run -e BASE_URL=https://kilimani.staging.soma.co.ke \
//          -e OWNER_EMAIL=owner@kilimani.local \
//          -e OWNER_PASSWORD=change-me-in-prod \
//          tests/load/login_and_list.js
//
// Stages model the §1 expectation that a typical Kenyan secondary school
// has 200–2 000 students and 20–60 staff, with peak login bursts at start
// of term and end-of-month fees runs. The thresholds below match the SLO
// in §17 (p95 < 400 ms, error rate < 1 %).

import http from 'k6/http';
import { check, sleep, group } from 'k6';
import { Trend, Rate } from 'k6/metrics';

const BASE_URL = __ENV.BASE_URL || 'http://kilimani.lvh.me:5000';
const OWNER_EMAIL = __ENV.OWNER_EMAIL || 'owner@kilimani.local';
const OWNER_PASSWORD = __ENV.OWNER_PASSWORD || 'change-me-in-prod';

const loginLatency = new Trend('login_latency', true);
const listLatency = new Trend('list_students_latency', true);
const errors = new Rate('errors');

export const options = {
  stages: [
    { duration: '30s', target: 20 },   // ramp to 20 VUs
    { duration: '2m',  target: 50 },   // sustained "normal day" load
    { duration: '1m',  target: 200 },  // start-of-term burst
    { duration: '30s', target: 0 },    // ramp down
  ],
  thresholds: {
    'http_req_duration{endpoint:login}':    ['p(95)<600'],
    'http_req_duration{endpoint:students}': ['p(95)<400'],
    'errors':                               ['rate<0.01'],
    'http_req_failed':                      ['rate<0.01'],
  },
};

function login() {
  const res = http.post(
    `${BASE_URL}/auth/login`,
    JSON.stringify({ email: OWNER_EMAIL, password: OWNER_PASSWORD }),
    {
      headers: { 'Content-Type': 'application/json' },
      tags: { endpoint: 'login' },
    },
  );
  loginLatency.add(res.timings.duration);
  const ok = check(res, {
    'login 200': r => r.status === 200,
    'login returns access_token': r => r.json('accessToken') !== '',
  });
  errors.add(!ok);
  return ok ? res.json('accessToken') : null;
}

function listStudents(token) {
  const res = http.get(`${BASE_URL}/students?page=1&pageSize=25`, {
    headers: { Authorization: `Bearer ${token}` },
    tags: { endpoint: 'students' },
  });
  listLatency.add(res.timings.duration);
  const ok = check(res, {
    'students 200': r => r.status === 200,
    'students has items array': r => Array.isArray(r.json('items')),
  });
  errors.add(!ok);
}

export default function () {
  let token;
  group('auth.login', () => {
    token = login();
  });

  if (!token) {
    sleep(1);
    return;
  }

  group('students.list', () => {
    listStudents(token);
  });

  // Pace: a real teacher / bursar pages through the list once every few
  // seconds. Anything tighter is unrealistic and just chews CPU.
  sleep(Math.random() * 3 + 1);
}
