import test from 'node:test';
import assert from 'node:assert/strict';
import { dateTime, itineraryDate, timelineDays } from '../../src/utils/presentation.js';
import { adminPath, bookingPath, tourPath, withQuery } from '../../src/routes/paths.js';
import { newGuestToken, workspaceBase, workspaceKey } from '../../src/utils/workspace.js';

test('timeline keeps all days and sorts local activities without changing input order', () => {
  const source = [{ day: 2, time: '09:00' }, { day: 1, time: '16:00' }, { day: 1, time: '08:00' }];
  assert.deepEqual(timelineDays(source).map(([day, stops]) => [day, stops.map(stop => stop.time)]), [[1, ['08:00', '16:00']], [2, ['09:00']]]);
  assert.equal(source[0].day, 2);
  assert.match(dateTime('2027-01-27T00:00:00Z', 'Asia/Tokyo'), /09:00/);
});

test('routes preserve tenant scope and encode identifiers and search terms', () => {
  assert.equal(workspaceKey('/t/krung-travel/admin/guides'), 'krung-travel');
  assert.equal(workspaceBase('/t/agency-two/booking'), '/t/agency-two');
  assert.equal(workspaceBase('/t/invalid%20work/tours'), '');
  assert.equal(bookingPath('KT-01&other'), '/booking?code=KT-01%26other');
  assert.equal(tourPath('a/b'), '/tours/a%2Fb');
  assert.equal(adminPath('schedule'), '/admin/schedule');
  assert.equal(withQuery('/tours', { search: 'Hội An', empty: '', guests: 2 }), '/tours?search=H%E1%BB%99i+An&guests=2');
});

test('new booking and support credentials use 32 random bytes', () => {
  const first = newGuestToken();
  assert.match(first, /^[0-9a-f]{64}$/);
  assert.notEqual(first, newGuestToken());
});

test('Itinerary days advance from the departure’s local date through a year boundary', () => {
  const start = '2026-12-31T18:00:00Z';
  assert.equal(itineraryDate(start, 'Asia/Ho_Chi_Minh', 1), '1 thg 1, 2027');
  assert.equal(itineraryDate(start, 'Asia/Ho_Chi_Minh', 2), '2 thg 1, 2027');
});
