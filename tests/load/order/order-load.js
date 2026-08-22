import { submitOrder } from './scenario.js';
export const options = { stages: [{ duration: '2m', target: 20 }, { duration: '10m', target: 20 }, { duration: '2m', target: 0 }], thresholds: { http_req_failed: ['rate<0.01'], http_req_duration: ['p(95)<500'] } };
export default function () { submitOrder(0.1); }
