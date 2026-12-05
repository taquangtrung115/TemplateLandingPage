import { expect, test } from '@playwright/test';
import { phone, provision } from '../../../fixtures/workspace.js';

test('VirtualFit places a SKU order and reloads its tracking details', async ({ page, request }) => {
  const workspace = await provision(request, ['virtualfit']);
  await page.goto(workspace.url(5178, '/products/linen-shirt'), { waitUntil: 'domcontentloaded' });
  await page.getByRole('button', { name: 'L', exact: true }).click();
  await page.getByRole('button', { name: 'Trắng', exact: true }).click();
  await expect(page.getByText('VF-LIN-WHT-L', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Đặt hàng ngay' }).click();
  await page.getByLabel('Họ tên').fill('VirtualFit Browser Customer');
  await page.getByLabel('Số điện thoại').fill(phone);
  await page.getByLabel('Phương thức giao').selectOption('StorePickup');
  await page.getByRole('button', { name: 'Chọn thanh toán' }).click();
  await page.getByRole('radio', { name: 'Thanh toán khi nhận hàng' }).check();
  await page.getByRole('button', { name: 'Xác nhận đặt hàng' }).click();
  await expect(page.getByRole('heading', { name: 'Đã tiếp nhận đơn hàng' })).toBeVisible();
  await page.getByRole('link', { name: 'Theo dõi đơn', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'VF-LIN-WHT-L' })).toBeVisible();
  await page.reload({ waitUntil: 'domcontentloaded' });
  await page.getByLabel('Số điện thoại đặt hàng').fill(phone);
  await page.getByRole('button', { name: 'Tìm đơn' }).click();
  await expect(page.getByRole('cell', { name: 'VF-LIN-WHT-L' })).toBeVisible();
});
