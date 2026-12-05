import { expect, test } from '@playwright/test';
import { phone, provision } from '../../../fixtures/workspace.js';

test('Photo Print configures a print, submits checkout, and retrieves the same order', async ({ page, request }) => {
  const workspace = await provision(request, ['photoprint']);
  await page.goto(workspace.url(5177, '/services/in-anh-10x15'), { waitUntil: 'domcontentloaded' });
  await page.getByRole('checkbox', { name: /gửi album gốc/i }).check();
  await page.getByLabel('Số bản in').fill('3');
  await page.getByRole('button', { name: 'Thêm vào giỏ' }).click();
  await page.getByRole('status').getByRole('link', { name: 'Xem giỏ hàng', exact: true }).click();
  await page.getByRole('link', { name: 'Tiếp tục đặt in' }).click();
  await page.getByLabel('Họ và tên').fill('Photo Browser Customer');
  await page.getByLabel('Số điện thoại').fill(phone);
  await page.getByLabel('Cách nhận ảnh').selectOption('Pickup');
  await page.getByLabel('Thanh toán', { exact: true }).selectOption('Cash');
  await page.getByRole('button', { name: 'Gửi đơn đặt in' }).click();
  await expect(page.getByRole('heading', { name: 'Tiệm đã nhận đơn' })).toBeVisible();
  const main = page.getByRole('main');
  await main.getByRole('link', { name: 'Tra cứu đơn', exact: true }).click();
  const code = await page.getByLabel('Mã đơn').inputValue();
  expect(code).toMatch(/^PA-/);
  await page.getByLabel('Số điện thoại').fill(phone);
  await main.getByRole('button', { name: 'Tra cứu', exact: true }).click();
  await expect(page.getByRole('heading', { name: code })).toBeVisible();
  await expect(page.getByText(/In ảnh lụa 4R · .* · 3 bản/)).toBeVisible();
});
