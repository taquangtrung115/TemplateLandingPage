import assert from 'node:assert/strict';
import test from 'node:test';
import { localDate, minuteLabel, timeSlots } from '../../src/models/restaurant.js';
import { workspaceBase, workspaceKey } from '../../src/utils/workspace.js';

test('Guest slots use Vietnam time and fit entirely within opening hours', () => {
  const now = new Date('2026-11-28T10:15:00Z');
  const profile = { opensAtMinute: 960, closesAtMinute: 1200, bookingMinutes: 90 };
  assert.equal(localDate(0, now), '2026-11-28');
  assert.equal(localDate(1, new Date('2026-11-28T18:00:00Z')), '2026-11-30');
  assert.deepEqual(timeSlots(profile, '2026-11-28', now), [1050, 1080, 1110]);
  assert.deepEqual(timeSlots(profile, '', now), []);
  assert.deepEqual(timeSlots(profile, '2026-11-27', now), []);
  assert.equal(minuteLabel(1440), '24:00');
});

test('Workspace paths keep distinct tenants when opened standalone or from OnePortal', () => {
  assert.equal(workspaceBase('/t/quan-thu-hai/admin/kho'), '/t/quan-thu-hai');
  assert.equal(workspaceKey('/t/quan-thu-hai/admin/kho'), 'quan-thu-hai');
  assert.equal(workspaceBase('/admin'), '');
  assert.equal(workspaceKey('/admin'), 'bep-than');
});

test('A slot that starts now expires while a slot ending at closing remains available', () => {
  const profile = { opensAtMinute: 18 * 60, closesAtMinute: 20 * 60, bookingMinutes: 90 };
  assert.deepEqual(timeSlots(profile, '2027-02-01', new Date('2027-02-01T11:00:00Z')), [1110]);
  assert.deepEqual(timeSlots(profile, '2027-02-01', new Date('2027-02-01T11:30:00Z')), []);
});
