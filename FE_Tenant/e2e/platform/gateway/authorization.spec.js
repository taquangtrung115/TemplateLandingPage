import { expect } from '@playwright/test';
import { workspaceTest as test, gateway, root } from '../../fixtures/workspace.js';

test('Gateway validates signatures, exposes trace and CORS, and preserves server tenant authorization', async ({ request, companies }) => {
  const { companyA, companyB, token } = companies;
  const route = gateway + '/api/v1/platform/tenants';
  const anonymous = await request.get(route);
  expect(anonymous.status()).toBe(401);
  const forged = await request.get(route, { headers: { Authorization: `Bearer ${token.slice(0, -8)}forged00` } });
  expect(forged.status()).toBe(401);
  const valid = await request.get(route, { headers: { Authorization: `Bearer ${token}`, Origin: 'http://127.0.0.1:5185' } });
  expect(valid.ok()).toBeTruthy(); expect(valid.headers()['x-trace-id']).toBeTruthy();
  expect(valid.headers()['access-control-allow-origin']).toBe('http://127.0.0.1:5185');
  const escalation = await request.post(gateway + root(companyB) + '/products', {
    headers: { Authorization: `Bearer ${token}`, 'X-Tenant-Key': companyA.key, 'X-Tenant-Id': companyA.id, 'X-Role': 'Admin' },
    data: { code: 'FORGED', name: 'Denied', unit: 'Unit', price: 1 },
  });
  expect(escalation.status()).toBe(403);
});
