import { ChevronsUpDown, ChevronLeft, ChevronRight } from 'lucide-react';
import { vi } from '../i18n/vi';

const tones = {
  Present: 'good', Active: 'good', Approved: 'good', Paid: 'good', Participating: 'good', Hired: 'good', Published: 'good', Finalized: 'good',
  Pending: 'warn', Late: 'warn', Probation: 'warn', Onboarding: 'info', Leave: 'info', Trip: 'info', Calculated: 'info',
  Rejected: 'danger', Terminated: 'danger', Locked: 'neutral', Critical: 'danger', Urgent: 'warn', Routine: 'good',
};

export function Badge({ value }) {
  return <span className={'badge ' + (tones[value] || 'neutral')}><i />{vi.statuses[value] || value}</span>;
}

export function Avatar({ name, tone = 0 }) {
  const initials = name.trim().split(/\s+/).slice(-2).map(word => word[0]).join('');
  return <span className={'avatar tone-' + (tone % 5)} aria-hidden="true">{initials}</span>;
}

export function Panel({ title, action, children, className = '' }) {
  return <section className={'panel ' + className}>
    {title && <header className="panel-head"><h2>{title}</h2>{action}</header>}{children}
  </section>;
}

export function Resource({ resource, children, pending = 'Đang tải dữ liệu…' }) {
  if (resource.error) return <div className="resource-error" role="alert"><p>{resource.error}</p><button type="button" className="button" onClick={resource.refresh}>Tải lại</button></div>;
  if (resource.loading) return <p role="status" className="loading">{pending}</p>;
  return resource.data === null ? null : children(resource.data);
}

export function Pager({ page, count, size = 50, onChange }) {
  if (page === 1 && count < size) return null;
  return <div className="pager">
    <button type="button" className="icon-button" aria-label="Trang trước" disabled={page === 1} onClick={() => onChange(page - 1)}><ChevronLeft /></button>
    <span className="digits">Trang {page}</span>
    <button type="button" className="icon-button" aria-label="Trang tiếp" disabled={count < size} onClick={() => onChange(page + 1)}><ChevronRight /></button>
  </div>;
}

export function Filter({ label, value, choices, onChange, all }) {
  return <label className="filter"><span className="sr-only">{label}</span><select value={value ?? ''} onChange={event => onChange(event.target.value)}>
    {all && <option value="">{all}</option>}{choices.map(([key, name]) => <option key={key} value={key}>{name}</option>)}
  </select><ChevronsUpDown size={14} aria-hidden="true" /></label>;
}
