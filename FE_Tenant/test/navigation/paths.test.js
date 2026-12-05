import { expect, it } from 'vitest';
import { paths, tenantPath } from '../../src/routes/paths';

it('preserves the selected application in tenant settings and member deep links', () => {
  expect(tenantPath('company-a', 'settings', 'virtualfit')).toBe('/tenants/company-a/settings?app=virtualfit');
  expect(tenantPath('company-b', 'members', 'hrm')).toBe('/tenants/company-b/members?app=hrm');
  expect(tenantPath(undefined, 'members', 'hrm')).toBe(paths.tenants);
  expect(tenantPath('company-a', 'store')).toBe('/tenants/company-a/apps');
});
