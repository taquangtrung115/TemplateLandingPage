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
