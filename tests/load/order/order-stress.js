import { submitOrder } from './scenario.js';
export const options = { stages: [{ duration: '2m', target: 20 }, { duration: '2m', target: 50 }, { duration: '2m', target: 100 }, { duration: '2m', target: 0 }], thresholds: { http_req_failed: ['rate<0.05'] } };
export default function () { submitOrder(0.1); }
