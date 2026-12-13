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
  // A successful iframe load event alone is not proof that the app mounted.
  await page.route(workspace.url(5181, '/admin'), route => route.fulfill({
    status: 200, contentType: 'text/html', body: '<html><body>Unavailable</body></html>',
  }), { times: 1 });
  await page.getByRole('link', { name: 'HRM & Payroll', exact: true }).click();
  const frame = page.getByTitle('HRM & Payroll', { exact: true });
  await expect(frame).toHaveAttribute('src', workspace.url(5181, '/admin'));
  await expect(page.getByRole('link', { name: 'Mở trực tiếp' })).toBeVisible();
  await page.getByRole('button', { name: 'Thử tải lại' }).click();
  await expect(frame.contentFrame().getByRole('heading', { name: 'Đăng nhập HRM' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Mở trực tiếp' })).toHaveCount(0);
});
