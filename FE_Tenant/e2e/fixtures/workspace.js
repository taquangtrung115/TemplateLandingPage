import { expect, request as http, test as base } from '@playwright/test';
import { randomUUID } from 'node:crypto';

export const gateway = 'http://127.0.0.1:54622';
export const landing = 'http://127.0.0.1:5183';
export const quoting = 'http://127.0.0.1:5184';
export const email = 'platform@oneportal.test';
export const password = 'Synthetic-password-123!';
export const phone = '0912345678';

export async function api(request, route, { method = 'GET', data, token } = {}) {
  const response = await request.fetch(gateway + route, {
    method, data, headers: token ? { Authorization: 'Bearer ' + token } : {},
  });
  expect(response.ok(), `${method} ${route}: ${await response.text()}`).toBe(true);
  const body = await response.json();
  expect(body.isSuccess).toBe(true);
  return body.value;
}

export const root = (company, app = 'quoting') => `/t/${company.key}/api/v1/${app}`;

export async function login(page) {
  await page.getByLabel('Email', { exact: true }).fill(email);
  await page.locator('input[type=password]').fill(password);
  await page.getByRole('button', { name: /^Đăng nhập$/i }).click();
}

async function platformToken(request) {
  const session = await api(request, '/api/v1/auth/login', { method: 'POST', data: { email, password } });
  return session.token;
}

async function createWorkspace(request, token, applications, key, name) {
  const { tenant } = await api(request, '/api/v1/platform/tenants', {
    method: 'POST', token, data: { key, name, applications, adminEmail: email },
  });
  return tenant;
}

export async function provision(request, applications, key = 'pw-app-' + randomUUID().slice(0, 12)) {
  const token = await platformToken(request);
  const tenant = await createWorkspace(request, token, applications, key, 'Browser workspace ' + key);
  return {
    key: tenant.key, token,
    endpoint: app => root(tenant, app),
    url: (port, path = '/') => `http://127.0.0.1:${port}/t/${tenant.key}${path}`,
  };
}

export function vietnamDateIn(days) {
  const future = new Date(Date.now() + days * 86_400_000);
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Ho_Chi_Minh' }).format(future);
}

export const workspaceTest = base.extend({
  companies: [async ({}, use, workerInfo) => {
    const request = await http.newContext();
    try {
      const token = await platformToken(request);
      const serial = randomUUID().slice(0, 8) + '-' + workerInfo.project.name;
      const apps = ['landing', 'quoting'];
      const companyA = await createWorkspace(request, token, apps, `pw-${serial}-a`, `Browser A ${serial}`);
      const companyB = await createWorkspace(request, token, apps, `pw-${serial}-b`, `Browser B ${serial}`);
      const send = (path, method = 'GET', data) => api(request, path, { method, data, token });
      const groupA = (await send(root(companyA) + '/product-groups')).groups[0];
      const groupB = (await send(root(companyB) + '/product-groups')).groups[0];
      const productA = await send(root(companyA) + '/products', 'POST', {
        code: 'BROWSER-PRODUCT', name: 'Only company A', unit: 'Unit', price: 25000, groupId: groupA.id,
      });
      await send(root(companyB) + '/products', 'POST', {
        code: 'BROWSER-PRODUCT', name: 'Only company B', unit: 'Unit', price: 90000, groupId: groupB.id,
      });
      const templateA = (await send(root(companyA, 'landing') + '/templates'))[0];
      const secondEmail = `admin-${serial}@oneportal.test`;
      const members = `/api/v1/platform/tenants/${companyB.id}/applications/quoting/members`;
      await send('/api/v1/platform/users', 'POST', { email: secondEmail, password, fullName: 'Other Administrator', role: 'User' });
      await send(members, 'PUT', { email: secondEmail, role: 'Admin', isActive: true });
      await send(members, 'PUT', { email, role: 'User', isActive: true });
      await use({ companyA, companyB, productA, templateA, token, send });
    } finally {
      await request.dispose();
    }
  }, { scope: 'worker' }],
});
