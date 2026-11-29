import { useEffect, useId, useRef, useState } from 'react';
import './EmployeeTagPicker.css';

const searchKey = value => String(value ?? '').toLocaleLowerCase('vi').normalize('NFD')
  .replace(/[\u0300-\u036f]/g, '').replaceAll('đ', 'd');
const employeeCode = employee => employee?.employeeCode || employee?.code;

export default function EmployeeTagPicker({ id, label, employees = [], value, onChange, onSearch,
  multiple = false, required = false, pending = false, initialEmployees = [] }) {
  const prefix = useId();
  const inputId = id || prefix + '-input';
  const listId = prefix + '-list';
  const input = useRef(null);
  const [search, setSearch] = useState('');
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const [known, setKnown] = useState(() => Object.fromEntries(initialEmployees.map(row => [row.id, row])));
  const selected = multiple ? value ?? [] : value ? [value] : [];
  const hasSelection = selected.length > 0;
  const terms = searchKey(search).trim().split(/\s+/).filter(Boolean);
  const matches = employees.filter(row => !selected.includes(row.id) && terms.every(term =>
    searchKey((row.fullName || row.name) + ' ' + (employeeCode(row) || '')).includes(term))).slice(0, 30);

  useEffect(() => {
    input.current?.setCustomValidity(required && !hasSelection ? 'Chọn ít nhất một nhân viên từ danh sách.' : '');
  }, [required, hasSelection]);

  function updateSearch(text) {
    setSearch(text);
    setActive(0);
    onSearch?.(text);
  }

  function select(row) {
    setKnown(current => ({ ...current, [row.id]: row }));
    onChange(multiple ? [...selected, row.id] : row.id);
    updateSearch('');
    setOpen(multiple);
    input.current?.focus();
  }

  function remove(key) {
    onChange(multiple ? selected.filter(item => item !== key) : null);
    input.current?.focus();
  }

  function keyDown(event) {
    if (event.key === 'Escape' && open) {
      event.stopPropagation();
      setOpen(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      setOpen(true);
      const direction = event.key === 'ArrowDown' ? 1 : -1;
      setActive(index => open ? Math.max(0, Math.min(matches.length - 1, index + direction)) : 0);
    } else if (event.key === 'Enter' && open) {
      event.preventDefault();
      if (matches[active]) select(matches[active]);
    } else if (event.key === 'Backspace' && !search && hasSelection) {
      event.preventDefault();
      remove(selected.at(-1));
    }
  }

  return <div className="employee-picker" onBlur={event => {
    if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false);
  }}>
    <div className="employee-picker-input">
      {selected.map(key => {
        const row = employees.find(employee => employee.id === key) ?? known[key];
        const name = row?.fullName ?? row?.name ?? 'Nhân viên đã chọn';
        return <span key={key} className="employee-picker-tag">
          <span>{name}{employeeCode(row) && <small>{employeeCode(row)}</small>}</span>
          <button type="button" aria-label={'Bỏ chọn ' + name} onClick={() => remove(key)}>×</button>
        </span>;
      })}
      <input ref={input} id={inputId} type="text" role="combobox" aria-label={label} autoComplete="off"
        aria-expanded={open} aria-controls={open ? listId : undefined}
        aria-activedescendant={open && matches[active] ? listId + '-' + active : undefined}
        aria-autocomplete="list" aria-required={required || undefined}
        placeholder={hasSelection ? (multiple ? 'Thêm nhân viên' : 'Đổi người') : 'Tìm tên hoặc mã nhân viên'}
        value={search} onFocus={() => setOpen(true)} onChange={event => { updateSearch(event.target.value); setOpen(true); }}
        onKeyDown={keyDown} />
    </div>
    {open && <div className="employee-picker-results" id={listId} role="listbox" aria-label={label}>
      {pending && matches.length === 0 && <p role="status">Đang tìm nhân viên…</p>}
      {!pending && matches.length === 0 && <p role="status">Không có nhân viên phù hợp.</p>}
      {matches.map((row, index) => <div key={row.id} id={listId + '-' + index} role="option"
        aria-selected={index === active} onPointerMove={() => setActive(index)}
        onMouseDown={event => event.preventDefault()} onClick={() => select(row)}>
        <span>{row.fullName || row.name}</span>
        {employeeCode(row) && <small>{employeeCode(row)}</small>}
      </div>)}
    </div>}
  </div>;
}
