import axios from 'axios';
import { assertCurrentScope, scopeRequest, workspaceKey } from '../utils/tenantScope';
import { readToken } from '../utils/authStorage';
import { vi } from '../i18n/vi';

const configured = (import.meta.env.VITE_API_BASE_URL || '').trim().replace(/\/api\/v1\/?$/, '').replace(/\/+$/, '');
const origin = configured ? new URL(configured, window.location.origin).origin : '';
const client = axios.create({ timeout: 20000, headers: { Accept: 'application/json' } });

client.interceptors.request.use(config => {
  const key = workspaceKey();
  const token = readToken(key);
  scopeRequest(config, key, token, origin);
  if (token && !config.publicRequest) config.headers.Authorization = 'Bearer ' + token;
  return config;
});

function requireCurrent(response) {
  const key = workspaceKey();
  return assertCurrentScope(response, key, readToken(key));
}

function messageOf(data) {
  if (Array.isArray(data?.errors)) return data.errors.map(item => item.message || item.errorMessage).filter(Boolean).join(' ');
  if (data?.errors && typeof data.errors === 'object') return Object.values(data.errors).flat().join(' ');
  return data?.error?.message || data?.title;
}

client.interceptors.response.use(requireCurrent, error => {
  if (axios.isCancel(error)) throw error;
  requireCurrent(error.response || error);
  const status = error.response?.status;
  throw Object.assign(new Error(messageOf(error.response?.data) || vi.api[status] || vi.api.failed), { status });
});

export async function request(method, url, options = {}) {
  const { data } = await client.request({ ...options, method, url });
  if (!data || typeof data !== 'object') throw new Error(vi.api.failed);
  if (data.isSuccess === false || data.isFailure === true) throw new Error(messageOf(data) || vi.api.failed);
  return Object.hasOwn(data, 'value') ? data.value : data;
}
