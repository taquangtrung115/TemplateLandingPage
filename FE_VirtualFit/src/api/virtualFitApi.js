import { request } from './axios';

const get = (url, params, signal) => request('get', url, { params, signal });
const save = (url, data, method = 'put') => request(method, url, { data });
const add = (url, data) => save(url, data, 'post');

export const catalogApi = {
  categories: (signal, includeInactive) => get('/categories', { includeInactive }, signal),
  products: (params, signal) => get('/products', params, signal),
  product: (slug, signal) => get('/products/' + encodeURIComponent(slug), null, signal),
  saveCategory: (id, data) => id ? save('/categories/' + id, data) : add('/categories', data),
  removeCategory: id => request('delete', '/categories/' + id),
  saveProduct: (id, data) => id ? save('/products/' + id, data) : add('/products', data),
  removeProduct: id => request('delete', '/products/' + id),
  saveSkus: (id, data) => save('/products/' + id + '/skus', data),
  images: (id, signal) => get('/products/' + id + '/images', null, signal),
  removeImage: (id, imageId) => request('delete', '/products/' + id + '/images/' + imageId),
  uploadImage: (id, file) => {
    const data = new FormData();
    data.set('file', file);
    return add('/products/' + id + '/images', data);
  },
};

export const inventoryApi = {
  skus: (params, signal) => get('/inventory/skus', params, signal),
  adjust: data => add('/inventory/adjust', data),
  ledger: (params, signal) => get('/inventory/ledger', params, signal),
  receipts: (params, signal) => get('/inventory/receipts', params, signal),
  createReceipt: data => add('/inventory/receipts', data),
  setReceiptStatus: (receipt, action) => save('/inventory/receipts/' + receipt.id + '/' + action, { expectedRevision: receipt.revision }),
};

export const orderApi = {
  validateCart: items => add('/cart/validate', { items }),
  checkout: data => add('/orders', data),
  track: (orderCode, phone, signal) => request('post', '/orders/track', { data: { orderCode, phone }, signal }),
  list: (params, signal) => get('/orders', params, signal),
  detail: (id, signal) => get('/orders/' + id, null, signal),
  setStatus: (id, data) => save('/orders/' + id + '/status', data),
  dashboard: signal => get('/dashboard', null, signal),
};

export const billApi = {
  track: (params, signal) => request('post', '/bills/track', { data: params, signal }),
  list: (params, signal) => get('/bills', params, signal),
  detail: (id, signal) => get('/bills/' + id, null, signal),
  issue: orderId => add('/bills/issue-from-order/' + orderId, null),
  void: (id, data) => save('/bills/' + id + '/void', data),
};

export const paymentApi = {
  config: signal => get('/payments/config', null, signal),
  saveConfig: data => save('/payments/config', data),
  confirmMomo: data => add('/payments/momo-confirm', data),
  confirmBank: data => add('/payments/bank-confirm', data),
  list: (params, signal) => get('/payments', params, signal),
  verify: (id, data) => save('/payments/' + id + '/verify', data),
};
