import { request } from './client.js';
import { withQuery } from '../routes/paths.js';

const post = (path, data) => request(path, { method: 'POST', data });
const admin = (path, options = {}) => request('/admin' + path, { ...options, authorized: true });

export const travelApi = {
  search: (filters, signal) => request(withQuery('/tours', filters), { signal }),
  tour: (slug, signal) => request('/tours/' + encodeURIComponent(slug), { signal }),
  availability: (id, guests, signal) => request(withQuery('/departures/' + id + '/availability', { guests }), { signal }),
  hold: input => post('/bookings', input),
  booking: (input, signal) => request('/bookings/track', { method: 'POST', data: input, signal }),
  cancel: input => post('/bookings/cancel', input),
  pay: input => post('/payments', input),
  settings: signal => request('/settings', { signal }),
  ticket: input => post('/support', input),
  trackTicket: input => post('/support/track', input),
  login: input => post('/auth/login', input),
  context: signal => request('/context', { authorized: true, signal }),
  queue: async (section, page, signal) => {
    const result = await admin(withQuery('/' + section, { page, includePageInfo: true }), { signal });
    return Array.isArray(result) ? { items: result, hasMore: result.length === 30 } : result;
  },
  schedule: (id, from, to, signal) => admin(withQuery('/guides/' + id + '/schedule', { from, to }), { signal }),
  readiness: (days, page, signal) => admin(withQuery('/departure-readiness', { days, page }), { signal }),
  manifest: (id, signal) => admin('/departures/' + encodeURIComponent(id) + '/manifest', { signal }),
  save: (section, id, data) => admin('/' + section + (id ? '/' + id : ''), { method: id || section === 'settings' ? 'PUT' : 'POST', data }),
  removeBlock: id => admin('/guide-blocks/' + id, { method: 'DELETE' }),
};
