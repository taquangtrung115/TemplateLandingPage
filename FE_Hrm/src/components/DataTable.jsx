import { useId, useMemo, useState } from 'react';
import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react';
import { vi } from '../i18n/vi';

const collator = new Intl.Collator('vi', { numeric: true, sensitivity: 'base' });

export default function DataTable({ title, columns, rows, empty = vi.empty, rowKey = row => row.id, sticky = true }) {
  const titleId = useId();
  const [sort, setSort] = useState({ key: '', direction: 'ascending' });
  const selected = columns.find(column => column.key === sort.key);
  const ordered = useMemo(() => {
    if (!selected) return rows;
    const value = selected.sort || (row => row[selected.key]);
    return [...rows].sort((a, b) => {
      const left = value(a);
      const right = value(b);
      const comparison = typeof left === 'number' && typeof right === 'number' ? left - right : collator.compare(left ?? '', right ?? '');
      return sort.direction === 'ascending' ? comparison : -comparison;
    });
  }, [rows, selected, sort.direction]);

  return <div className={'table-wrapper' + (sticky ? ' sticky-first' : '')} role="region" tabIndex={0} aria-labelledby={titleId}>
    <table><caption className="sr-only" id={titleId}>{title}</caption>
      <thead><tr>{columns.map(column => {
        const active = sort.key === column.key;
        const Icon = !active ? ArrowUpDown : sort.direction === 'ascending' ? ArrowUp : ArrowDown;
        return <th key={column.key} scope="col" aria-sort={active ? sort.direction : undefined}>
          {column.sort === false ? column.label : <button type="button" onClick={() => setSort({
            key: column.key, direction: active && sort.direction === 'ascending' ? 'descending' : 'ascending',
          })}>{column.label}<Icon size={13} aria-hidden="true" /></button>}
        </th>;
      })}</tr></thead>
      <tbody>{ordered.map(row => <tr key={rowKey(row)}>{columns.map((column, index) => {
        const Cell = index === 0 ? 'th' : 'td';
        return <Cell scope={index === 0 ? 'row' : undefined} key={column.key}>{column.render ? column.render(row) : row[column.key] ?? '—'}</Cell>;
      })}</tr>)}
      {rows.length === 0 && <tr><td colSpan={columns.length} className="empty-cell">{empty}</td></tr>}</tbody>
    </table>
  </div>;
}
