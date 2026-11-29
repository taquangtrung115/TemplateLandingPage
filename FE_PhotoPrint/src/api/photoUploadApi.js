import { isDemoMode, request } from './axios';
import { validateUpload } from '../utils/fileUpload';
import { getSafeResourceUrl } from '../utils/safeUrl';
import { workspaceApiBase, workspaceKey } from '../utils/tenantScope';

export function photoAssetUrl(value) {
  if (isDemoMode && typeof value === 'string' && value.startsWith('blob:' + location.origin + '/')) return value;
  const match = typeof value === 'string' ? /^(?:\/t\/([a-z0-9-]+))?\/api\/v1\/photoprint(\/uploads\/[^/]+)$/.exec(value) : null;
  if (match) {
    if (match[1] && match[1] !== workspaceKey()) return null;
    return getSafeResourceUrl(workspaceApiBase() + match[2]);
  }
  return getSafeResourceUrl(value);
}

export async function uploadPhoto(file, kind, signal) {
  validateUpload(file, kind);
  const data = new FormData();
  data.append('file', file);
  const payload = await request('post', '/uploads/photos', { data, params: { kind }, signal });
  const fileUrl = photoAssetUrl(typeof payload === 'string' ? payload : payload?.tenantFileUrl || payload?.fileUrl || payload?.originalFileUrl || payload?.url);
  if (!fileUrl) throw new Error('Máy chủ chưa trả về địa chỉ ảnh đã tải lên.');
  return { fileUrl, thumbnailUrl: photoAssetUrl(payload?.thumbnailUrl) || fileUrl };
}

export async function loadProtectedPhoto(value, signal) {
  const safe = photoAssetUrl(value);
  if (!safe || isDemoMode) return safe;
  const expected = new URL(workspaceApiBase(), window.location.origin);
  const url = new URL(safe, window.location.origin);
  const prefix = expected.pathname + '/uploads/';
  if (url.origin !== expected.origin || !url.pathname.startsWith(prefix)) return null;
  const name = url.pathname.slice(prefix.length);
  if (!/^(?:public-)?[a-f0-9]{32}\.(?:jpg|png|webp)$/.test(name)) return null;
  const blob = await request('get', '/uploads/' + name, { signal, responseType: 'blob' });
  return URL.createObjectURL(blob);
}
