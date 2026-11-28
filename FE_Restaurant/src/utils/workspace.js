const workspacePattern = /^\/t\/([a-z0-9][a-z0-9-]{1,62})(?:\/|$)/;
const fallbackKey = import.meta.env?.VITE_RESTAURANT_TENANT_KEY || 'bep-than';

export const APP_KEY = 'restaurant';
export const workspaceKey = (path = window.location.pathname) => path.match(workspacePattern)?.[1] || fallbackKey;
export const workspaceBase = (path = window.location.pathname) => {
  const key = path.match(workspacePattern)?.[1];
  return key ? '/t/' + key : '';
};

const sessions = new Map();
export const staffSessionExpired = 'restaurant:staff-session-expired';
function accessKey(group) {
  return [APP_KEY, workspaceKey(), group].join(':');
}

export function readSession(group) {
  const key = accessKey(group);
  try { return window.sessionStorage.getItem(key) ?? sessions.get(key) ?? ''; }
  catch { return sessions.get(key) ?? ''; }
}

export function writeSession(group, value) {
  const key = accessKey(group);
  if (value) sessions.set(key, value);
  else sessions.delete(key);
  try {
    if (value) window.sessionStorage.setItem(key, value);
    else window.sessionStorage.removeItem(key);
  } catch { /* Embedded browsers can restrict session storage. */ }
}

export function newTrackingKey() {
  return Array.from(crypto.getRandomValues(new Uint8Array(32)), byte => byte.toString(16).padStart(2, '0')).join('');
}

export function newRequestId() {
  return crypto.randomUUID();
}

export function notifyPortalNavigation() {
  if (window.parent === window) return;
  const fallback = new URL(window.location.origin);
  fallback.port = '5176';
  const configured = import.meta.env.VITE_PORTAL_ORIGIN ||
    (import.meta.env.DEV ? fallback.origin : 'https://oneportal-workspace.vercel.app');
  try {
    const portal = new URL(configured);
    const isLocal = portal.protocol === 'http:' && ['localhost', '127.0.0.1', '[::1]'].includes(portal.hostname);
    if (portal.origin !== configured || (portal.protocol !== 'https:' && !isLocal)) return;
    const { pathname, search } = window.location;
    window.parent.postMessage({ type: 'oneportal:navigation', path: pathname + search }, portal.origin);
  } catch { /* The app also runs standalone. */ }
}
