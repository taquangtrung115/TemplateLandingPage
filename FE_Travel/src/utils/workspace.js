const workspacePattern = /^\/t\/([a-z0-9][a-z0-9-]{1,62})(?:\/|$)/;
export const workspaceKey = (path = window.location.pathname) => path.match(workspacePattern)?.[1] || 'krung-travel';
export const workspaceBase = (path = window.location.pathname) => {
  const key = path.match(workspacePattern)?.[1];
  return key ? '/t/' + key : '';
};

const sessions = new Map();
export const staffSessionExpired = 'travel:staff-session-expired';
function storageKey(group, code = '') {
  return ['travel', workspaceKey(), group, code].join(':');
}

export function readSession(group, code) {
  const key = storageKey(group, code);
  try { return window.sessionStorage.getItem(key) ?? sessions.get(key) ?? ''; }
  catch { return sessions.get(key) ?? ''; }
}

export function writeSession(group, code, value) {
  const key = storageKey(group, code);
  if (value) sessions.set(key, value);
  else sessions.delete(key);
  try {
    if (value) window.sessionStorage.setItem(key, value);
    else window.sessionStorage.removeItem(key);
  } catch { /* Keep the in-memory session on browsers with restricted storage. */ }
}

export function newGuestToken() {
  return Array.from(crypto.getRandomValues(new Uint8Array(32)), value => value.toString(16).padStart(2, '0')).join('');
}

export async function fingerprint(value) {
  const hash = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(value));
  return Array.from(new Uint8Array(hash), byte => byte.toString(16).padStart(2, '0')).join('');
}

export function notifyPortalNavigation() {
  if (window.parent === window) return;
  const fallback = new URL(window.location.origin);
  fallback.port = '5176';
  const configured = import.meta.env.VITE_PORTAL_ORIGIN || (import.meta.env.DEV ? fallback.origin : 'https://oneportal-workspace.vercel.app');
  try {
    const portal = new URL(configured);
    if (portal.origin !== configured || !(portal.protocol === 'https:' || portal.protocol === 'http:' &&
      ['localhost', '127.0.0.1', '[::1]'].includes(portal.hostname))) return;
    const { pathname, search } = window.location;
    if (pathname.includes('/admin')) window.parent.postMessage({ type: 'oneportal:navigation', path: pathname + search }, portal.origin);
  } catch { /* Travel also runs outside the shell. */ }
}
