import { expect, test } from '@playwright/test';
import { provision } from '../../../fixtures/workspace.js';

test('Portal discovers installed apps and preserves the workspace when opening HRM', async ({ page, request }) => {
  const workspace = await provision(request, ['hrm', 'restaurant']);
  await page.goto('http://127.0.0.1:5176/', { waitUntil: 'domcontentloaded' });
  await page.getByLabel('Mã workspace').fill(workspace.key.toUpperCase());
  await page.getByRole('button', { name: 'Mở workspace' }).click();
  await expect(page.getByRole('heading', { name: 'Chọn ứng dụng' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Nhà hàng', exact: true })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Quoting', exact: true })).toHaveCount(0);
  await page.getByRole('link', { name: 'HRM & Payroll', exact: true }).click();
  const frame = page.getByTitle('HRM & Payroll', { exact: true });
  await expect(frame).toHaveAttribute('src', workspace.url(5181, '/admin'));
  await expect(frame.contentFrame().getByRole('heading', { name: 'Đăng nhập HRM' })).toBeVisible();
});
