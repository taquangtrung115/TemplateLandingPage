export const APP_KEY = 'hrm';
export const workspacePattern = /^[a-z0-9][a-z0-9-]{1,62}$/;
const route = /^\/t\/([a-z0-9][a-z0-9-]{1,62})(?:\/|$)/;
const globalRoutes = new Set(['/auth/login', '/auth/me', '/auth/contexts']);
const stale = () => new DOMException('Workspace hoặc phiên đăng nhập đã thay đổi.', 'AbortError');

export const workspaceBasename = (path = window.location.pathname) => {
  const key = path.match(route)?.[1];
  return key ? '/t/' + key : '';
};

export const workspaceKey = (path = window.location.pathname) => {
  const base = workspaceBasename(path);
  return base ? base.slice(3) : null;
};

export function scopeRequest(config, key, token, configuredOrigin = '') {
  const path = config.url;
  if (typeof path !== 'string' || !/^\/(?!\/)[a-z0-9%/{_-]/i.test(path)
    || /[\\\u0000-\u0020#?]/.test(path) || /(?:^|\/)(?:\.|%2e){1,2}(?:\/|$)/i.test(path)
    || /%(?:2f|5c)/i.test(path)) {
    throw new Error('Đường dẫn API không hợp lệ.');
  }
  if (!globalRoutes.has(path) && !workspacePattern.test(key || '')) throw new Error('Chọn workspace HRM.');
  config.hrmScope = { key, token };
  config.baseURL = configuredOrigin + (globalRoutes.has(path) ? '/api/v1' : '/t/' + key + '/api/v1/' + APP_KEY);
  return config;
}

export function assertCurrentScope(result, key, token) {
  const scope = result?.config?.hrmScope;
  if (scope && (scope.key !== key || scope.token !== token)) throw stale();
  return result;
}
