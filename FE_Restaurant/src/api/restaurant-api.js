import { request } from './client.js';

function filtered(path, options) {
  const search = new URLSearchParams(Object.entries(options).filter(([, value]) => value !== '' && value != null));
  return search.size ? path + '?' + search : path;
}

function admin(path, options) {
  return request('/admin' + path, { ...options, authorized: true });
}

export const restaurantApi = {
  menu: signal => request('/menu', { signal }),
  reserve: data => request('/reservations', { method: 'POST', data }),
  track: data => request('/reservations/track', { method: 'POST', data }),
  login: data => request('/auth/login', { method: 'POST', data }),
  context: (token, signal) => request('/context', { authorized: true, token, signal }),
  catalog: signal => admin('/catalog', { signal }),
  ingredients: signal => admin('/ingredients', { signal }),
  saleOptions: signal => admin('/sale-options', { signal }),
  saveProfile: data => admin('/profile', { method: 'PUT', data }),
  saveEntry: (collection, id, data) => admin('/' + collection + (id ? '/' + id : ''), { method: id ? 'PUT' : 'POST', data }),
  reservations: (filters, signal) => admin(filtered('/reservations', filters), { signal }),
  floor: signal => admin('/floor', { signal }),
  seatWalkIn: data => admin('/floor/walk-ins', { method: 'POST', data }),
  tables: (id, signal) => admin('/reservations/' + id + '/available-tables', { signal }),
  updateReservation: (id, data) => admin('/reservations/' + id, { method: 'PUT', data }),
  documents: (filters, signal) => admin(filtered('/stock-documents', filters), { signal }),
  document: (id, signal) => admin('/stock-documents/' + id, { signal }),
  postStock: data => admin('/stock-documents', { method: 'POST', data }),
  postSale: data => admin('/sales', { method: 'POST', data }),
  reverseSale: (id, data) => admin('/sales/' + id + '/reversal', { method: 'POST', data }),
};
