// #region Workspace and app routes
export const WorkspaceKeyPattern = /^[a-z0-9][a-z0-9-]{1,62}$/;
export const PlatformPath = '/platform';
export const AdminPath = '/admin';
const legacyStorefrontApps = new Set(['landing', 'quoting', 'photoprint', 'virtualfit']);

export function isAdminPath(path) {
  return /^\/admin(?:\/|$)/.test(path);
}

export function isEmbeddedWorkspacePath(appKey, path) {
  return isAdminPath(path)
    || (appKey === 'hrm' && /^\/me(?:\/|$)/.test(path))
    || (appKey === 'quoting' && (path === '/' || /^\/quotations(?:\/|$)/.test(path)))
    || (appKey === 'landing' && /^\/customize(?:\/|$)/.test(path));
}

export function storefrontLocation(origin, tenantKey, appKey, route = '/', suffix = '') {
  const legacyDefault = legacyStorefrontApps.has(appKey) && tenantKey === appKey + '-default';
  const path = legacyDefault ? route : workspacePath(tenantKey, null, route);
  const url = new URL(origin);
  url.pathname = path;
  return url.href + suffix;
}

export function workspaceApplicationLinks(app, tenantKey) {
  if (!app.origin) return null;
  return {
    admin: new URL(workspacePath(tenantKey, null, AdminPath), app.origin).href,
    user: storefrontLocation(app.origin, tenantKey, app.key, app.key === 'hrm' ? '/me' : '/'),
  };
}

export function workspacePath(tenantKey, appKey, subpath = '', suffix = '') {
  return `/t/${tenantKey}${appKey ? `/${appKey}` : ''}${subpath}${suffix}`;
}

export function readPortalRoute(url) {
  const { pathname, search, hash } = url;
  if (pathname === '/') return { page: 'home' };
  if (pathname === PlatformPath || pathname === `${PlatformPath}/`) return { page: 'platform', search };

  const match = /^\/t\/([a-z0-9][a-z0-9-]{1,62})(?:\/([^/]+)(\/.*)?)?\/?$/.exec(pathname);
  if (!match) return { page: 'notFound' };

  const [, tenantKey, appKey, subpath = ''] = match;
  const route = { page: 'workspace', tenantKey, appKey, subpath, suffix: search + hash };
  if (appKey && !subpath && new URLSearchParams(search).get('open') === 'user') route.openUserPage = true;
  return route;
}

export function readEmbeddedLocation(path, appOrigin, appKey) {
  if (typeof path !== 'string' || !path.startsWith('/t/') || path.includes('\\')) return null;

  const url = new URL(path, appOrigin);
  const match = /^\/t\/([a-z0-9][a-z0-9-]{1,62})(\/.*)?$/.exec(url.pathname);
  if (url.origin !== appOrigin || !match) return null;

  const [, tenantKey, subpath = ''] = match;
  return { tenantKey, url: url.href, portalPath: workspacePath(tenantKey, appKey, subpath, url.search + url.hash) };
}
// #endregion
