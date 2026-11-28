import { useId, useMemo, useState } from 'react';
import { CalendarDays, ChevronLeft, ChevronRight, Plus } from 'lucide-react';
import { hrmApi } from '../api/hrm-api';
import { useResource } from '../hooks/use-resource';
import { Editor, check, date, optionsFor, select } from '../components/Fields';
import { Avatar, Filter, Pager, Panel, Resource } from '../components/Primitives';
import Tabs from '../components/Tabs';
import { clockText, dateRange, displayDate, isWeekend, localClock, number, stepDate, timeMinutes, vietnamDate, weekday } from '../utils/dates';

export const timelineViews = [['day', 'Ngày'], ['week', 'Tuần'], ['month', 'Tháng'], ['year', 'Năm']];
const legends = [['HC', 'Hành chính'], ['CA1', 'Ca sáng'], ['CA2', 'Ca chiều'], ['CA3', 'Ca đêm'], ['Leave', 'Nghỉ phép'], ['Trip', 'Công tác'], ['Holiday', 'Ngày lễ']];

export default function TimelinePage({ self = false, compact = false }) {
  const [mode, setMode] = useState('day');
  const [anchorDate, setAnchor] = useState(vietnamDate);
  const [page, setPage] = useState(1);
  const [departmentId, setDepartment] = useState('');
  const [branchId, setBranch] = useState('');
  const [shiftId, setShift] = useState('');
  const [batch, setBatch] = useState(null);
  const [calendar, setCalendar] = useState('');
  const data = useResource(signal => hrmApi.timeline(self, { mode, anchorDate, page: self ? undefined : page, departmentId: departmentId || undefined,
    branchId: branchId || undefined, shiftId: shiftId || undefined }, signal), [mode, anchorDate, page, departmentId, branchId, shiftId].join(':'));
  const org = useResource(hrmApi.organization, 'timeline-org', !self);
  const shifts = useResource(hrmApi.shifts, 'timeline-shifts', !self);
  const setDate = value => { if (value) { setAnchor(value); setPage(1); } };
  const changeMode = value => { setMode(value); setPage(1); setCalendar(''); };
  const openMonth = day => { setDate(day); changeMode('month'); };

  return <div className="stack">
    {!compact && <header className="page-head"><div><div className="section-meta"><CalendarDays size={15} />Lịch làm việc</div>
      <h1>{self ? 'Lịch làm của tôi' : 'Timeline phân ca'}</h1></div>
      {!self && <button className="button primary" onClick={() => setBatch({ start: anchorDate, end: anchorDate })}><Plus />Phân ca hàng loạt</button>}</header>}
    <Panel className="timeline-panel">
      <Tabs options={timelineViews} value={mode} onChange={changeMode} label="Góc nhìn timeline">
        <div className="timeline-controls">
          <div className="toolbar"><button className="icon-button bordered" aria-label="Về trước" onClick={() => setDate(stepDate(anchorDate, mode, -1))}><ChevronLeft /></button>
            <button className="button" onClick={() => setDate(vietnamDate())}>Hôm nay</button>
            <button className="icon-button bordered" aria-label="Về sau" onClick={() => setDate(stepDate(anchorDate, mode, 1))}><ChevronRight /></button>
            <input className="date-control" type="date" min="1900-01-01" max="2100-12-31" aria-label="Ngày xem" value={anchorDate} onChange={event => setDate(event.target.value)} />
          </div>
          {!self && <div className="toolbar">
            <Filter label="Phòng ban" value={departmentId} choices={optionsFor(org.data?.departments)} all="Mọi phòng ban" onChange={value => { setDepartment(value); setPage(1); }} />
            <Filter label="Chi nhánh" value={branchId} choices={optionsFor(org.data?.branches)} all="Mọi chi nhánh" onChange={value => { setBranch(value); setPage(1); }} />
            <Filter label="Ca làm việc" value={shiftId} choices={optionsFor(shifts.data, 'code')} all="Mọi ca" onChange={value => { setShift(value); setPage(1); }} />
          </div>}
        </div>
        <div className="chart-legend timeline-legend">{legends.map(([code, label]) => <span key={code}><i className={'shift-' + code} />{label}</span>)}</div>
        <Resource resource={data}>{result => {
          const selected = result.employees.find(row => row.id === calendar);
          const assign = self ? null : (employee, day) => setBatch({ employeeIds: [employee.id], start: day, end: day });
          return <>
            <div className="timeline-range"><strong>{displayDate(result.start)}{result.start !== result.end ? ' – ' + displayDate(result.end) : ''}</strong>
              {mode === 'year' && <Filter label="Lịch chi tiết năm" value={calendar} all="Tổng hợp theo tháng" choices={optionsFor(result.employees)} onChange={setCalendar} />}</div>
            {result.employees.length === 0 ? <p className="loading">Chưa có nhân viên trong phạm vi đã chọn</p> :
              mode === 'day' ? <DayGantt result={result} assign={assign} />
                : mode === 'year' ? selected ? <YearCalendar employee={selected} result={result} openMonth={openMonth} /> : <YearHeatmap result={result} openMonth={openMonth} />
                  : <ShiftMatrix result={result} detailed={mode === 'week'} assign={assign} />}
            {!self && <Pager page={page} count={result.employees.length} size={25} onChange={setPage} />}
          </>;
        }}</Resource>
      </Tabs>
    </Panel>
    {batch && <BatchAssignment batch={batch} shifts={shifts.data} onClose={() => setBatch(null)} onDone={data.refresh} />}
  </div>;
}

function TimelineTable({ title, header, children, style, className = '' }) {
  const id = useId();
  return <div className={'table-wrapper sticky-first timeline-table ' + className} role="region" tabIndex={0} aria-labelledby={id}>
    <table style={style}><caption className="sr-only" id={id}>{title}</caption>
      <thead><tr><th scope="col">Nhân viên</th>{header}</tr></thead><tbody>{children}</tbody></table>
  </div>;
}

function EmployeeHeading({ employee }) {
  return <th scope="row"><div className="cell-person"><Avatar name={employee.name} tone={employee.name.length} />
    <span><strong>{employee.name}</strong><small>{employee.code} · {employee.department}</small></span></div></th>;
}

function dayLabel(item) {
  if (!item) return 'Chưa phân ca';
  return [item.code || legends.find(([code]) => code === item.status)?.[1] || item.status, item.code && clockText(item.startTime) + '–' + clockText(item.endTime),
    item.firstIn && 'Vào ' + clockText(item.firstIn), item.lastOut && 'Ra ' + clockText(item.lastOut), item.overtimeHours > 0 && 'OT ' + number(item.overtimeHours) + ' giờ'].filter(Boolean).join(' · ');
}

function shiftCode(item) {
  return ['Leave', 'Trip', 'Holiday'].includes(item?.status) ? item.status : item?.code || '';
}

function DayGantt({ result, assign }) {
  const hours = Array.from({ length: 24 }, (_, hour) => String(hour).padStart(2, '0'));
  const now = result.start === vietnamDate() ? timeMinutes(localClock(new Date())) : null;
  function bar(start, end, CSS, caption) {
    const left = timeMinutes(start);
    const right = timeMinutes(end);
    return <span className={CSS} style={{ left: left / 14.4 + '%', width: ((right <= left ? 1440 : right) - left) / 14.4 + '%' }}>{caption}</span>;
  }
  return <TimelineTable title="Timeline 24 giờ" className="gantt" header={<th scope="col"><div className="gantt-track hour-labels">{hours.map(hour => <span key={hour}>{hour}</span>)}</div></th>}>
    {result.employees.map(employee => {
      const item = employee.shifts[0];
      const stage = <>
        {now !== null && <span className="now-line" style={{ left: now / 14.4 + '%' }} aria-hidden="true" />}
        {item?.code && bar(item.startTime, item.endTime, 'gantt-planned shift-' + shiftCode(item), item.code)}
        {item?.firstIn && item?.lastOut && bar(item.firstIn, item.lastOut, 'gantt-actual', '')}
        {item && !item.code && <span className={'shift-chip shift-' + shiftCode(item)}>{dayLabel(item)}</span>}
      </>;
      return <tr key={employee.id}><EmployeeHeading employee={employee} /><td>
        {assign ? <button type="button" className="gantt-track" title={dayLabel(item)} aria-label={employee.name + ' · ' + dayLabel(item)}
          onClick={() => assign(employee, result.start)}>{stage}</button> : <div className="gantt-track" title={dayLabel(item)}>{stage}</div>}
      </td></tr>;
    })}
  </TimelineTable>;
}

function ShiftMatrix({ result, detailed, assign }) {
  const days = dateRange(result.start, result.end);
  const holidays = new Map(result.holidays.map(row => [row.holidayDate, row.name]));
  return <TimelineTable title={detailed ? 'Lịch ca theo tuần' : 'Lịch ca theo tháng'} className={detailed ? 'weekly' : 'monthly'}
    header={<>{days.map(day => <th scope="col" key={day} className={holidays.has(day) || isWeekend(day) ? 'off-day' : ''} title={holidays.get(day)}>
      <strong>{detailed ? weekday(day) : day.slice(-2)}</strong>{detailed && <small>{day.slice(-2)}</small>}</th>)}<th scope="col">Tổng</th></>}>
    {result.employees.map(employee => {
      const byDay = new Map(employee.shifts.map(row => [row.date, row]));
      return <tr key={employee.id}><EmployeeHeading employee={employee} />{days.map(day => {
        const item = byDay.get(day);
        const code = shiftCode(item) || (holidays.has(day) ? 'Holiday' : '');
        const caption = { Leave: 'P', Trip: 'CT', Holiday: 'L' }[code] || code || '·';
        const chip = <><span>{caption}</span>{detailed && item?.firstIn && <small>{clockText(item.firstIn)} / {clockText(item.lastOut)}</small>}</>;
        const css = 'shift-chip shift-' + code;
        const label = employee.name + ' · ' + displayDate(day) + ' · ' + dayLabel(item);
        return <td key={day} className={holidays.has(day) || isWeekend(day) ? 'off-day' : ''}>
          {assign ? <button className={css} title={label} aria-label={label} onClick={() => assign(employee, day)}>{chip}</button>
            : <span className={css} title={label}>{chip}</span>}</td>;
      })}<td className="digits">{employee.shifts.filter(row => row.firstIn).length} vào ca<br /><small>{number(employee.shifts.reduce((sum, row) => sum + row.overtimeHours, 0))} h OT</small></td></tr>;
    })}
  </TimelineTable>;
}

function YearHeatmap({ result, openMonth }) {
  const months = Array.from({ length: 12 }, (_, index) => stepDate(result.start, 'month', index));
  return <TimelineTable title="Tổng hợp ca năm" className="yearly" header={months.map((month, index) => <th scope="col" key={month}>T{index + 1}</th>)}>
    {result.employees.map(employee => <tr key={employee.id}><EmployeeHeading employee={employee} />{months.map(month => {
      const parts = employee.shifts.filter(row => row.date.startsWith(month.slice(0, 7)));
      const expected = parts.filter(row => row.code && !['Leave', 'Trip', 'Holiday'].includes(row.status)).length;
      const actual = parts.filter(row => row.code && row.firstIn && !['Leave', 'Trip', 'Holiday'].includes(row.status)).length;
      const leave = parts.filter(row => row.status === 'Leave').length;
      const overtime = parts.reduce((sum, row) => sum + row.overtimeHours, 0);
      const percentage = expected ? Math.round(actual * 100 / expected) : null;
      return <td key={month}><button className={'heat-cell' + (percentage >= 80 ? ' high' : percentage >= 50 ? ' medium' : '')}
        onClick={() => openMonth(month)} title={employee.name + ' · ' + month.slice(0, 7)}>
        <strong>{percentage === null ? '—' : percentage + '%'}</strong><small>{leave} phép · {number(overtime)} h</small></button></td>;
    })}</tr>)}
  </TimelineTable>;
}

function YearCalendar({ result, employee, openMonth }) {
  const shifts = useMemo(() => new Map(employee.shifts.map(row => [row.date, row])), [employee.shifts]);
  const holidays = new Set(result.holidays.map(row => row.holidayDate));
  const months = Array.from({ length: 12 }, (_, index) => stepDate(result.start, 'month', index));
  return <div className="year-calendar">{months.map((first, index) => {
    const last = stepDate(stepDate(first, 'month', 1), 'day', -1);
    const day = new Date(first + 'T12:00:00Z').getUTCDay();
    return <section key={first}><button className="text-link" onClick={() => openMonth(first)}>Tháng {index + 1}</button>
      <div className="mini-calendar">{Array.from({ length: (day + 6) % 7 }, (_, empty) => <span key={'empty-' + empty} />)}
        {dateRange(first, last).map(date => <span key={date} className={'shift-' + (shiftCode(shifts.get(date)) || (holidays.has(date) ? 'Holiday' : ''))}
          title={displayDate(date) + ' · ' + dayLabel(shifts.get(date))}>{date.slice(-2)}</span>)}
      </div></section>;
  })}</div>;
}

function BatchAssignment({ batch, shifts, onClose, onDone }) {
  const [search, setSearch] = useState('');
  const [ids, setIds] = useState(batch.employeeIds || []);
  const people = useResource(signal => hrmApi.employees({ search, pageSize: 50 }, signal), search);
  return <Editor title="Phân ca làm việc" fields={[
    select('shiftId', 'Ca làm việc', optionsFor(shifts?.filter(row => row.isActive), 'name')),
    date('start', 'Từ ngày'), date('end', 'Đến ngày'), check('weekdaysOnly', 'Chỉ từ thứ Hai đến thứ Sáu'),
  ]} initial={{ ...batch, weekdaysOnly: batch.start !== batch.end }} onClose={onClose} onDone={onDone}
    onSave={(values, signal) => {
      if (!ids.length) throw new Error('Chọn ít nhất một nhân viên.');
      return hrmApi.assignShifts({ ...values, employeeIds: ids }, signal);
    }}>
    <label className="search-input"><input placeholder="Tìm nhân viên để phân ca" aria-label="Tìm người phân ca" value={search} onChange={event => setSearch(event.target.value)} /></label>
    <p className="muted">{ids.length} nhân viên được chọn</p>
    <Resource resource={people}>{rows => <div className="check-list">{rows.filter(row => !row.isDemo && row.status !== 'Terminated').map(row =>
      <label key={row.id} className="check-field"><input type="checkbox" checked={ids.includes(row.id)}
        onChange={event => setIds(current => event.target.checked ? [...current, row.id] : current.filter(id => id !== row.id))} />{row.fullName} · {row.employeeCode}</label>)}</div>}</Resource>
  </Editor>;
}
