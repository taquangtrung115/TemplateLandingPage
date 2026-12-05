import { expect } from '@playwright/test';
import { workspaceTest as test, landing, login } from '../../../fixtures/workspace.js';

test('FE_TemplateLandingPage keeps guest drafts scoped and resumes the server-save flow after login', async ({ page, companies }) => {
  const { companyA, companyB, templateA } = companies;
  const errors = []; page.on('pageerror', error => errors.push(error.message));
  await page.goto(`${landing}/t/${companyA.key}/customize/${templateA.id}`);
  await expect(page.getByRole('heading', { name: /Workspace starter/ }).first()).toBeVisible();
  await page.getByTitle('Lưu bản nháp và mở danh sách', { exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Bản nháp trên thiết bị này' })).toBeVisible();
  await expect(page.getByText(/Workspace starter/).first()).toBeVisible();
  await page.goto(`${landing}/t/${companyB.key}/drafts`);
  await expect(page.getByRole('heading', { name: 'Bản nháp trên thiết bị này' })).toBeVisible();
  await expect(page.getByText(/Workspace starter/)).toHaveCount(0);
  await page.goto(`${landing}/t/${companyA.key}/customize/${templateA.id}`);
  await expect(page.getByRole('button', { name: 'Lưu server', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Lưu server', exact: true }).click();
  await expect(page.getByLabel('Email', { exact: true })).toBeVisible();
  await login(page);
  await expect(page.getByText('Đã lưu bản nháp làm việc trên máy chủ.', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Tạo version', exact: true }).click();
  await expect(page.getByText('Đã tạo phiên bản v1.', { exact: true })).toBeVisible();
  expect(errors).toEqual([]);
});
