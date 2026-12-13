import { request } from './axios';
import { paged } from './photoProductApi';

export const photoOrderApi = {
  create: (data, signal) => request('post', '/orders', { data, signal }),
  track: (params, signal) => request('post', '/orders/track', { data: params, signal }),
  list: async (params, signal) => paged(await request('get', '/orders', { params, signal })),
  setStatus: (id, data) => request('put', '/orders/' + encodeURIComponent(id) + '/status', { data }),
  reviewFiles: (id, data, signal) => request('put', '/orders/' + encodeURIComponent(id) + '/file-review', { data, signal }),
  confirmOfflinePayment: (id, data, signal) => request('post', '/orders/' + encodeURIComponent(id) + '/offline-payment', { data, signal }),
};
