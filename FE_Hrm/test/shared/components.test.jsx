import React from 'react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import DataTable from '../../src/components/DataTable';
import DialogModal from '../../src/components/DialogModal';
import TimelinePage from '../../src/pages/TimelinePage';
import { SelfRequestsPage } from '../../src/pages/me/SelfPages';
import WorkspaceGate from '../../src/components/WorkspaceGate';
import { hrmApi } from '../../src/api/hrm-api';
import { useAuth } from '../../src/contexts/AuthContext';

vi.mock('../../src/api/hrm-api', () => ({ hrmApi: {
  timeline: vi.fn(), requests: vi.fn(), vehicles: vi.fn(), benefitPolicies: vi.fn(), submitRequest: vi.fn(), assignedApprovals: vi.fn().mockResolvedValue([]),
} }));
vi.mock('../../src/contexts/AuthContext', () => ({ useAuth: vi.fn() }));
afterEach(cleanup);

describe('shared accessible controls', () => {
  beforeEach(() => {
    if (!HTMLDialogElement.prototype.showModal) HTMLDialogElement.prototype.showModal = function () { this.open = true; };
    if (!HTMLDialogElement.prototype.close) HTMLDialogElement.prototype.close = function () { this.open = false; };
  });

  it('sorts rows and exposes the sort direction on the column header', () => {
    render(<DataTable title="Nhân viên" columns={[{ key: 'name', label: 'Tên' }]}
      rows={[{ id: 1, name: 'Phúc' }, { id: 2, name: 'Anh' }]} />);
    const region = screen.getByRole('region', { name: 'Nhân viên' });
    const button = within(region).getByRole('button', { name: 'Tên' });
    fireEvent.click(button);
    expect(within(region).getByRole('columnheader').getAttribute('aria-sort')).toBe('ascending');
    expect(within(region).getAllByRole('rowheader').map(item => item.textContent)).toEqual(['Anh', 'Phúc']);
    fireEvent.click(button);
    expect(within(region).getByRole('columnheader').getAttribute('aria-sort')).toBe('descending');
  });

  it('dismisses a native dialog with the fallback only when pointer starts and ends outside', () => {
    const onClose = vi.fn();
    render(<DialogModal title="Hồ sơ" onClose={onClose}><p>Thông tin</p></DialogModal>);
    const dialog = screen.getByRole('dialog', { name: 'Hồ sơ' });
    dialog.getBoundingClientRect = () => ({ left: 10, right: 100, top: 10, bottom: 100 });
    const pointer = (type, x, y) => fireEvent(dialog, new MouseEvent(type, { bubbles: true, clientX: x, clientY: y }));
    pointer('pointerdown', 40, 40);
    pointer('pointerup', 2, 2);
    expect(onClose).not.toHaveBeenCalled();
    pointer('pointerdown', 2, 2);
    pointer('pointerup', 2, 2);
    expect(onClose).toHaveBeenCalledOnce();
    expect(dialog.getAttribute('closedby')).toBe('any');
  });
});

it('navigates the four timeline views using their API mode', async () => {
  const employee = { id: 'hr01', name: 'Minh Anh', code: 'NV-01', department: 'Kỹ thuật', shifts: [] };
  hrmApi.timeline.mockImplementation(async (_, { mode }) => ({
    start: '2026-11-01', end: { day: '2026-11-01', week: '2026-11-07', month: '2026-11-30', year: '2026-12-31' }[mode],
    employees: [employee], holidays: [],
  }));
  render(<TimelinePage self />);
  for (const [name, region, mode] of [['Ngày', 'Timeline 24 giờ', 'day'], ['Tuần', 'Lịch ca theo tuần', 'week'],
    ['Tháng', 'Lịch ca theo tháng', 'month'], ['Năm', 'Tổng hợp ca năm', 'year']]) {
    fireEvent.click(screen.getByRole('tab', { name }));
    expect(await screen.findByRole('region', { name: region })).toBeTruthy();
    expect(hrmApi.timeline).toHaveBeenLastCalledWith(true, expect.objectContaining({ mode }), expect.any(AbortSignal));
  }
});

it('keeps a member outside the admin route', () => {
  useAuth.mockReturnValue({ token: 'test-session', session: { loading: false, error: '' }, role: 'User' });
  render(<MemoryRouter initialEntries={['/admin']}><Routes><Route element={<WorkspaceGate admin />}>
    <Route path="/admin" element={<p>Admin view</p>} />
  </Route></Routes></MemoryRouter>);
  expect(screen.getByRole('alert').textContent).toContain('quyền quản trị');
  expect(screen.queryByText('Admin view')).toBeNull();
});

it('sends the actual next date for an overnight request at year end', async () => {
  hrmApi.requests.mockResolvedValue([]);
  hrmApi.assignedApprovals.mockResolvedValue([]);
  hrmApi.vehicles.mockResolvedValue([]);
  hrmApi.benefitPolicies.mockResolvedValue([]);
  hrmApi.submitRequest.mockResolvedValue('request-id');
  if (!HTMLDialogElement.prototype.showModal) HTMLDialogElement.prototype.showModal = function () { this.open = true; };
  if (!HTMLDialogElement.prototype.close) HTMLDialogElement.prototype.close = function () { this.open = false; };

  render(<MemoryRouter initialEntries={['/me/requests?kind=Correction']}><SelfRequestsPage /></MemoryRouter>);
  const editor = within(screen.getByRole('dialog', { name: 'Tạo đơn' }));
  fireEvent.change(editor.getByLabelText('Tiêu đề', { exact: false }), { target: { value: 'Hiệu chỉnh ca đêm' } });
  fireEvent.change(editor.getByLabelText('Ngày bắt đầu ca', { exact: false }), { target: { value: '2026-12-31' } });
  fireEvent.change(editor.getByLabelText('Giờ bắt đầu', { exact: false }), { target: { value: '22:00' } });
  fireEvent.change(editor.getByLabelText('Giờ kết thúc', { exact: false }), { target: { value: '06:00' } });
  fireEvent.click(editor.getByRole('checkbox', { name: 'Kết thúc vào ngày hôm sau' }));
  fireEvent.click(editor.getByRole('button', { name: 'Gửi đơn' }));
  await waitFor(() => expect(hrmApi.submitRequest).toHaveBeenCalledWith(expect.objectContaining({
    startDate: '2026-12-31', endDate: '2027-01-01', startTime: '22:00', endTime: '06:00', kind: 'Correction',
  }), expect.any(AbortSignal)));
  expect(hrmApi.submitRequest.mock.lastCall[0]).not.toHaveProperty('endsNextDay');
});
