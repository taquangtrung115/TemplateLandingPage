import { readSession, staffSessionExpired, workspaceKey, writeSession } from '../utils/workspace.js';

const base = (import.meta.env.VITE_API_BASE_URL || '').trim().replace(/\/api\/v1\/?$/, '').replace(/\/+$/, '');

export function scopeRequest(path, workspace) {
  if (!/^\/(?![\/\\])/.test(path) || /[\\\u0000-\u001f]/.test(path)) throw new Error('Đường dẫn API không hợp lệ.');
  return base + (path === '/auth/login' ? '/api/v1' : '/t/' + encodeURIComponent(workspace) + '/api/v1/travel') + path;
}

export function assertCurrentScope(workspace) {
  if (workspace !== workspaceKey()) throw new DOMException('Workspace đã thay đổi.', 'AbortError');
}

export async function request(path, { method = 'GET', data, signal, authorized = false } = {}) {
  const workspace = workspaceKey();
  const token = authorized ? readSession('staff') : '';
  const response = await fetch(scopeRequest(path, workspace), {
    method, signal, cache: 'no-store', credentials: 'omit',
    headers: { Accept: 'application/json', ...(data !== undefined ? { 'Content-Type': 'application/json' } : {}),
      ...(token ? { Authorization: 'Bearer ' + token } : {}) },
    body: data === undefined ? undefined : JSON.stringify(data),
  });
  assertCurrentScope(workspace);
  if (response.status === 401 && token && token === readSession('staff')) {
    writeSession('staff', '', '');
    window.dispatchEvent(new Event(staffSessionExpired));
  }
  const json = await response.json().catch(() => null);
  assertCurrentScope(workspace);
  if (!response.ok || !json || json.isSuccess === false) throw Object.assign(new Error(
    json?.error?.message || json?.title || json?.Title || (response.status === 429 ? 'Bạn gửi quá nhiều yêu cầu. Vui lòng đợi một phút.'
      : response.status === 401 || response.status === 403 ? 'Phiên đăng nhập chưa có quyền Travel tại workspace này.'
      : response.status === 404 ? 'Chưa tìm thấy dữ liệu hoặc workspace chưa bật Travel.'
      : 'Không thể tải dữ liệu Travel. Vui lòng thử lại.')), { status: response.status });
  return json.value ?? json;
}
