import assert from 'node:assert/strict';
import test from 'node:test';
import { isAdminPath, isEmbeddedWorkspacePath, readEmbeddedLocation, readPortalRoute, storefrontLocation, workspaceApplicationLinks, workspacePath } from '../../src/routes/portal-routes.js';

test('Admin routes stay in Portal and storefront links use the application origin', () => {
  assert.equal(isAdminPath('/admin/orders'), true);
  assert.equal(isAdminPath('/services'), false);
  assert.equal(isAdminPath('/administrator'), false);
  assert.equal(storefrontLocation('https://photos.example.test', 'photoprint-default', 'photoprint', '/services', '?q=10x15#result'),
    'https://photos.example.test/services?q=10x15#result');
  assert.equal(storefrontLocation('https://photos.example.test', 'acme', 'photoprint', '/services'),
    'https://photos.example.test/t/acme/services');
  assert.equal(storefrontLocation('https://travel.example.test', 'travel-default', 'travel', '/tours'),
    'https://travel.example.test/t/travel-default/tours');
  assert.equal(storefrontLocation('https://food.example.test', 'restaurant-default', 'restaurant'),
    'https://food.example.test/t/restaurant-default/');
});

test('workspace buttons preserve the tenant and select the intended standalone page', () => {
  const origin = 'https://app.example.test';
  assert.deepEqual(workspaceApplicationLinks({ key: 'hrm', origin }, 'acme'), {
    admin: `${origin}/t/acme/admin`, user: `${origin}/t/acme/me`,
  });
  assert.deepEqual(workspaceApplicationLinks({ key: 'restaurant', origin }, 'acme'), {
    admin: `${origin}/t/acme/admin`, user: `${origin}/t/acme/`,
  });
  assert.equal(workspaceApplicationLinks({ key: 'travel', origin: null }, 'acme'), null);
  assert.equal(readPortalRoute(new URL(`${origin}/t/acme/hrm?open=user`)).openUserPage, true);
  assert.equal(readPortalRoute(new URL(`${origin}/t/acme/hrm/admin?open=user`)).openUserPage, undefined);
});

test('known signed-in routes stay embedded and storefront routes open on the app origin', () => {
  assert.equal(isEmbeddedWorkspacePath('hrm', '/me/schedule'), true);
  assert.equal(isEmbeddedWorkspacePath('quoting', '/quotations/123/edit'), true);
  assert.equal(isEmbeddedWorkspacePath('landing', '/customize/template'), true);
  assert.equal(isEmbeddedWorkspacePath('landing', '/p/template/v/2'), false);
  assert.equal(isEmbeddedWorkspacePath('travel', '/tours'), false);
  assert.equal(isEmbeddedWorkspacePath('restaurant', '/me'), false);
});

test('Portal preserves the tenant, deep link and URL parameters', () => {
  const url = new URL('https://portal.example.test/t/acme/quoting/quotations/123?mode=edit#summary');
  const { page, tenantKey, appKey, subpath, suffix } = readPortalRoute(url);
  assert.equal(page, 'workspace');
  assert.equal(tenantKey, 'acme');
  assert.equal(appKey, 'quoting');
  assert.equal(workspacePath(tenantKey, null, subpath, suffix), '/t/acme/quotations/123?mode=edit#summary');
});

test('Only workspace paths from the embedded app become Portal links', () => {
  const origin = 'https://landing.example.test';
  assert.equal(readEmbeddedLocation('//other.test/t/acme/login', origin, 'landing'), null);
  assert.equal(readEmbeddedLocation('/t/../api/v1', origin, 'landing'), null);
  assert.equal(readEmbeddedLocation('/t/acme\\..\\..\\platform', origin, 'landing'), null);
  assert.deepEqual(readEmbeddedLocation('/t/next-site/login?q=1', origin, 'landing'), {
    tenantKey: 'next-site',
    url: `${origin}/t/next-site/login?q=1`,
    portalPath: '/t/next-site/landing/login?q=1',
  });
});

test('A standalone restaurant URL preserves the workspace, query and fragment', () => {
  assert.equal(storefrontLocation('https://food.example.test', 'bep-noi-bo', 'restaurant',
    '/', '?ref=oneportal#dat-ban'), 'https://food.example.test/t/bep-noi-bo/?ref=oneportal#dat-ban');
});
