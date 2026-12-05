import { expect } from '@playwright/test';
import { workspaceTest as test, login, quoting } from '../../../fixtures/workspace.js';

test('FE_Quoting switches company data and effective role without sharing records', async ({ page, companies }) => {
  const { companyA, companyB } = companies;
  await page.goto(`${quoting}/t/${companyA.key}/products`); await login(page);
  await expect(page.getByText('Only company A', { exact: true }).first()).toBeVisible();
  await expect(page.getByRole('button', { name: 'Thêm sản phẩm', exact: true })).toBeEnabled();
  await expect(page.getByRole('combobox', { name: 'Workspace', exact: true })).toHaveCount(0);
  await page.goto(`${quoting}/t/${companyB.key}/products`);
  await expect(page).toHaveURL(new RegExp(`/t/${companyB.key}/products$`));
  await expect(page.getByText('Only company B', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('Only company A', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Thêm sản phẩm', exact: true })).toBeDisabled();
});
