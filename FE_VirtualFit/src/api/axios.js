import axios from 'axios';
import { scopeRequest, assertCurrentScope } from '../utils/tenantScope';
import { readAuthToken } from '../utils/authStorage';

const client = axios.create({ timeout: 20000 });
client.interceptors.request.use(config => {
  scopeRequest(config);
  const token = readAuthToken();
  if (token && config.url !== '/auth/login') config.headers.Authorization = 'Bearer ' + token;
  return config;
});

function messageOf(data) {
  if (Array.isArray(data?.errors)) return data.errors.map(item => item.message || item.errorMessage || item).join(' ');
  if (data?.errors && typeof data.errors === 'object') return Object.values(data.errors).flat().join(' ');
  return data?.error?.message || data?.title;
}

client.interceptors.response.use(assertCurrentScope, error => {
  if (error.code === 'ERR_CANCELED') throw error;
  assertCurrentScope(error.response || error);
  const status = error.response?.status;
  const fallback = {
    401: 'Phiên đăng nhập đã hết hạn.',
    403: 'Bạn chưa có quyền thực hiện thao tác này.',
    404: 'Không tìm thấy dữ liệu hoặc workspace chưa bật VirtualFit.',
    409: 'Dữ liệu đã thay đổi. Vui lòng tải lại.',
    429: 'Bạn vừa gửi quá nhiều yêu cầu. Vui lòng thử lại sau.',
  };
  throw Object.assign(new Error(messageOf(error.response?.data) || fallback[status] || 'Không thể xử lý yêu cầu lúc này.'), { status });
});

export async function request(method, url, { signal, params, data } = {}) {
  const { data: payload } = await client.request({ method, url, signal, params, data });
  if (typeof payload === 'string' && /<(?:!doctype|html)/i.test(payload)) throw new Error('Gateway chưa trả dữ liệu VirtualFit.');
  if (payload?.isSuccess === false || payload?.isFailure === true) throw new Error(messageOf(payload) || 'Yêu cầu không được xử lý.');
  return payload && Object.hasOwn(payload, 'value') ? payload.value : payload;
}
