import { expect, test } from '@playwright/test';
import { api, phone, provision, vietnamDateIn } from '../../../fixtures/workspace.js';

test('Restaurant tracks an operator-confirmed reservation after reload', async ({ page, request }) => {
  const workspace = await provision(request, ['restaurant']);
  const endpoint = workspace.endpoint('restaurant');
  const date = vietnamDateIn(2);
  await page.goto(workspace.url(5180), { waitUntil: 'domcontentloaded' });
  await page.getByLabel('Ngày đến').fill(date);
  await page.getByLabel('Giờ đến').selectOption('1080');
  await page.getByLabel('Tên người đặt').fill('Restaurant Browser Customer');
  await page.getByLabel('Số điện thoại').fill(phone);
  await page.getByRole('button', { name: 'Gửi yêu cầu đặt bàn' }).click();
  await expect(page.getByRole('heading', { name: 'Quán đã nhận yêu cầu' })).toBeVisible();
  const trackingKey = await page.locator('#dat-ban input[readonly]').inputValue();
  const [code] = trackingKey.split('.');
  const { items } = await api(request, endpoint + '/admin/reservations?date=' + date, { token: workspace.token });
  const booking = items.find(item => item.code === code);
  expect(booking?.status).toBe('Pending');
  const tables = await api(request, endpoint + `/admin/reservations/${booking.id}/available-tables`, { token: workspace.token });
  await api(request, endpoint + '/admin/reservations/' + booking.id, {
    method: 'PUT', token: workspace.token,
    data: { status: 'Confirmed', expectedStatus: 'Pending', diningTableId: tables[0].id },
  });
  await page.reload({ waitUntil: 'domcontentloaded' });
  await expect(page.getByLabel('Mã tra cứu của bạn')).toHaveValue(trackingKey);
  await page.getByRole('button', { name: 'Kiểm tra trạng thái' }).click();
  await expect(page.locator('#tra-cuu').getByRole('status')).toHaveText('Đã xác nhận');
});
