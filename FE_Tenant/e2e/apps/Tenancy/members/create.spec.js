import { expect } from '@playwright/test';
import { workspaceTest as test, gateway, login, password } from '../../../fixtures/workspace.js';

test('Tenant admin creates a user for the selected app and remains usable on small screens', async ({ page, request, companies }, testInfo) => {
  const { companyA } = companies;
  await page.goto('/'); await login(page);
  await page.getByLabel('Tìm công ty').fill(companyA.key);
  await page.getByRole('button', { name: new RegExp(companyA.name) }).click();
  await page.getByRole('link', { name: 'Quản lý User', exact: true }).click();
  await page.getByRole('button', { name: 'Thêm người dùng', exact: true }).click();
  const dialog = page.getByRole('dialog', { name: 'Thêm người dùng' });
  await expect(dialog.getByText(companyA.name, { exact: true })).toBeVisible();
  const newEmail = `portal-${Date.now()}-${testInfo.project.name}@oneportal.test`;
  await dialog.getByLabel('Họ tên', { exact: true }).fill('Portal Created User');
  await dialog.getByLabel('Email', { exact: true }).fill(newEmail);
  await dialog.getByLabel('Mật khẩu ban đầu', { exact: true }).fill(password);
  await dialog.getByRole('button', { name: 'Tạo & cấp quyền', exact: true }).click();
  await expect(dialog).toHaveCount(0);
  await expect(page.getByText(newEmail, { exact: true })).toBeVisible();
  const contextsLogin = await request.post(gateway + '/api/v1/auth/login', { data: { email: newEmail, password } }); expect(contextsLogin.ok()).toBeTruthy();
  const newToken = (await contextsLogin.json()).value.token;
  const contexts = await request.get(gateway + '/api/v1/auth/contexts?appKey=quoting', { headers: { Authorization: `Bearer ${newToken}` } });
  const granted = (await contexts.json()).value.items; expect(granted).toHaveLength(1); expect(granted[0].tenantId).toBe(companyA.id); expect(granted[0].role).toBe('User');
  for (const width of [320,375,414,768,1440]) {
    await page.setViewportSize({ width, height:900 });
    await expect(page.getByRole('button', { name: 'Thêm người dùng', exact: true })).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
    await page.screenshot({ path: testInfo.outputPath(`portal-${width}.png`), fullPage:true });
    await page.getByRole('button', { name:'Thêm người dùng', exact:true }).click();
    await expect(page.getByRole('dialog')).toBeVisible();
    expect(await page.getByRole('dialog').evaluate(element => element.scrollWidth <= element.clientWidth)).toBeTruthy();
    await page.screenshot({ path: testInfo.outputPath(`portal-member-${width}.png`), fullPage:true });
    await page.getByRole('button', { name:'Đóng hộp thoại', exact:true }).click();
  }
});
