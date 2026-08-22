import http from 'k6/http';
import { check, sleep } from 'k6';
import { baseUrl, product } from './config.js';

export function submitOrder(compensationRate = 0) {
  const compensation = Math.random() < compensationRate;
  const response = http.post(`${baseUrl}/api/v1/demo-checkout`, JSON.stringify({
    shipToAddress: compensation ? `DEMO-SHIPPING-FAIL ${__VU}-${__ITER}` : `Stress Street ${__VU}-${__ITER}`,
    lines: [{ ...product, quantity: 1 }],
  }), {
    headers: {
      'Content-Type': 'application/json',
      'X-Cart-Session': `stress-${__VU}`,
      'Idempotency-Key': `${__VU}-${__ITER}-${Date.now()}`,
    },
    tags: { scenario: compensation ? 'compensation' : 'success' },
  });
  check(response, { 'checkout accepted': (result) => result.status === 202 });
  sleep(0.1);
}
