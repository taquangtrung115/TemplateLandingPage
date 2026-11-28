import { useCallback, useState } from 'react';
import useRequest from '../../hooks/useRequest';
import { Field, FilterSelect } from '../Common';

export function useAdminList(loader, defaults = {}, pageSize = 25) {
  const [page, setPage] = useState(1);
  const [filters, setFilters] = useState(defaults);
  const result = useRequest(useCallback(signal => loader({
    ...Object.fromEntries(Object.entries(filters).filter(([, value]) => value !== '' && value !== false)), page, pageSize,
  }, signal), [loader, filters, page, pageSize]));
  const filter = (name, value) => { setFilters(current => ({ ...current, [name]: value })); setPage(1); };
  return { result, filter, filters, setPage };
}

export function Tabs({ label, options, value, setValue }) {
  return <nav className="switch-tabs" aria-label={label}>
    {Object.entries(options).map(([key, title]) => <button key={key} type="button" aria-pressed={value === key} onClick={() => setValue(key)}>{title}</button>)}
  </nav>;
}

export function SearchFilters({ list, searchLabel = 'Tìm kiếm', statuses, extra }) {
  const [search, setSearch] = useState(list.filters.search || '');
  return <form className="surface filters" onSubmit={event => { event.preventDefault(); list.filter('search', search); }}>
    <Field label={searchLabel}><input value={search} maxLength={120} onChange={event => setSearch(event.target.value)} /></Field>
    {statuses && <FilterSelect label="Trạng thái" value={list.filters.status} onChange={value => list.filter('status', value)} options={statuses} />}
    {extra}
    <button className="button subtle">Tìm</button>
  </form>;
}

export function StateBadge({ value, labels }) {
  const tone = ['Paid', 'Delivered', 'Verified', 'Issued', 'Completed', 'Active'].includes(value) ? 'good'
    : ['Cancelled', 'Voided', 'Rejected', 'Failed', 'Inactive'].includes(value) ? 'bad' : 'normal';
  return <span className={'state ' + tone}>{labels[value] || value}</span>;
}
