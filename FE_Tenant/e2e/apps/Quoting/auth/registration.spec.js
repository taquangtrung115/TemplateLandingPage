import { expect } from '@playwright/test';
import { workspaceTest as test, password, quoting } from '../../../fixtures/workspace.js';

test('Quoting registration grants User access and keeps direct Admin routes closed', async ({ page, companies }, testInfo) => {
  const { companyA, send } = companies;
  await send(`/api/v1/platform/tenants/${companyA.id}/applications/quoting`, 'PUT', { isEnabled: true, allowSelfRegistration: true });
  await page.goto(`${quoting}/t/${companyA.key}/login`);
  await page.getByRole('link', { name: 'Chưa có tài khoản? Đăng ký' }).click();
  await expect(page).toHaveURL(new RegExp(`/t/${companyA.key}/register$`));
  const signupEmail = `signup-${Date.now()}-${testInfo.project.name}@oneportal.test`;
  await page.getByLabel(/^Họ tên/).fill('Browser Signup');
  await page.getByLabel(/^Email/).fill(signupEmail);
  await page.getByLabel(/^Mật khẩu/).fill(password);
  await page.getByLabel(/^Xác nhận mật khẩu/).fill(password);
  await page.getByRole('button', { name: 'Tạo tài khoản', exact: true }).click();
  await expect(page.getByText('Tạo tài khoản thành công', { exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Về đăng nhập' }).click();
  await page.getByLabel(/^Email/).fill(signupEmail); await page.locator('input[type=password]').fill(password); await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Đăng ký Quoting' })).toHaveCount(0);
  await expect(page).toHaveURL(new RegExp(`/t/${companyA.key}/?$`));
  await page.goto(`${quoting}/t/${companyA.key}/admin/members`);
  await expect(page).toHaveURL(new RegExp(`/t/${companyA.key}/?$`));
  await expect(page.getByRole('heading', { name: 'Thành viên workspace' })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Quản trị Quoting', exact: true })).toHaveCount(0);
  await expect(page.getByRole('combobox', { name: 'Workspace', exact: true })).toHaveCount(0);
});
