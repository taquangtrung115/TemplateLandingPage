import { vi } from '../i18n/vi.js';
import { APP_KEY, readSession, staffSessionExpired, workspaceKey, writeSession } from '../utils/workspace.js';

const configured = (import.meta.env.VITE_API_BASE_URL || '').trim().replace(/\/api\/v1\/?$/, '').replace(/\/+$/, '');
const base = configured ? new URL(configured, window.location.origin).origin : '';

export function scopeRequest(path, workspace) {
  if (!/^\/(?![\/\\])/.test(path) || /[\\\u0000-\u001f]/.test(path)) throw new Error(vi.api.invalid);
  const prefix = path === '/auth/login'
    ? '/api/v1'
    : '/t/' + encodeURIComponent(workspace) + '/api/v1/' + APP_KEY;
  return base + prefix + path;
}

export function assertCurrentScope(workspace) {
  if (workspace !== workspaceKey()) throw new DOMException(vi.api.workspaceChanged, 'AbortError');
}

export async function request(path, { method = 'GET', data, signal, authorized = false, token } = {}) {
  const workspace = workspaceKey();
  const access = authorized ? (token ?? readSession('staff')) : '';
  const response = await fetch(scopeRequest(path, workspace), {
    method, signal, cache: 'no-store', credentials: 'omit',
    headers: {
      Accept: 'application/json',
      ...(data === undefined ? {} : { 'Content-Type': 'application/json' }),
      ...(access ? { Authorization: 'Bearer ' + access } : {}),
    },
    body: data === undefined ? undefined : JSON.stringify(data),
  });
  assertCurrentScope(workspace);
  if (response.status === 401 && access && access === readSession('staff')) {
    writeSession('staff', '');
    window.dispatchEvent(new Event(staffSessionExpired));
  }
  const payload = await response.json().catch(() => null);
  assertCurrentScope(workspace);
  if (!response.ok || !payload || payload.isSuccess === false || payload.isFailure === true) {
    const violations = Array.isArray(payload?.errors) ? payload.errors.map(error => error.message || error.errorMessage).filter(Boolean).join(' ') : '';
    throw Object.assign(new Error(payload?.error?.message || violations || vi.api.status[response.status] || vi.api.failed), { status: response.status });
  }
  return Object.hasOwn(payload, 'value') ? payload.value : payload;
}
