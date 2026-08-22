import { submitOrder } from './scenario.js';
export const options = { vus: 10, duration: '2h', thresholds: { http_req_failed: ['rate<0.01'], http_req_duration: ['p(95)<500'] } };
export default function () { submitOrder(0.1); }
