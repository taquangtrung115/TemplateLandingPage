import { expect, test } from '@playwright/test';
import { gateway, phone, provision } from '../../../fixtures/workspace.js';

test('Travel holds seats and cancels the same booking from the tracking screen', async ({ page, request }) => {
  const key = 'krung-travel';
  const lookup = await request.get(gateway + '/api/v1/portal/workspaces/' + key + '/applications');
  if (lookup.status() === 404) await provision(request, ['travel'], key);

  await page.goto('http://127.0.0.1:5179/t/krung-travel/tours/halong', { waitUntil: 'domcontentloaded' });
  const departure = page.getByLabel('Ngày khởi hành');
  const open = departure.locator('option:not([disabled])').filter({ hasText: /chỗ/ }).first();
  await expect(open).toBeAttached();
  await departure.selectOption(await open.getAttribute('value'));
  await page.getByLabel('Họ tên').fill('Travel Browser Customer');
  await page.getByLabel('Email').fill('traveler@example.test');
  await page.getByLabel('Số điện thoại').fill(phone);
  await page.getByRole('checkbox', { name: /đồng ý điều kiện/i }).check();
  await page.getByRole('button', { name: 'Giữ chỗ và thanh toán' }).click();
  await expect(page).toHaveURL(/\/t\/krung-travel\/booking\?code=/);
  await expect(page.getByText('Đang giữ chỗ', { exact: true })).toBeVisible();
  await page.reload({ waitUntil: 'domcontentloaded' });
  await expect(page.getByText('Đang giữ chỗ', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Hủy giữ chỗ' }).click();
  await expect(page.getByText('Đã hủy', { exact: true })).toBeVisible();
});
