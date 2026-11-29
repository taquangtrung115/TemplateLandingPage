import { useState } from 'react';
import { FileUp, Plus } from 'lucide-react';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import DataTable from '../../components/DataTable';
import Tabs from '../../components/Tabs';
import { area, date, Editor, numeric } from '../../components/Fields';
import { Badge, Filter, Pager, Panel, Resource } from '../../components/Primitives';
import { displayDate, localClock, number, stepDate, vietnamDate } from '../../utils/dates';
import { RequestQueue } from './OperationsPages';

export const attendanceColumns = [
  { key: 'employeeName', label: 'Nhân viên' }, { key: 'employeeCode', label: 'Mã NV' },
  { key: 'paidDays', label: 'Công hưởng lương', render: row => number(row.paidDays) },
  { key: 'unpaidDays', label: 'Công chưa hưởng', render: row => number(row.unpaidDays) },
  { key: 'overtimeHours', label: 'Giờ tăng ca', render: row => number(row.overtimeHours) },
  { key: 'confirmedAtUtc', label: 'Nhân viên xác nhận', render: row => row.confirmedAtUtc ? displayDate(vietnamDate(new Date(row.confirmedAtUtc))) : 'Chưa xác nhận' },
];

export default function AttendancePage() {
  const [tab, setTab] = useState('daily');
  const [dateValue, setDate] = useState(vietnamDate);
  const [periodId, setPeriod] = useState('');
  const [page, setPage] = useState(1);
  const [edit, setEdit] = useState(null);
  const daily = useResource(signal => hrmApi.daily({ date: dateValue, page }, signal), dateValue + page, tab === 'daily');
  const periods = useResource(signal => hrmApi.attendancePeriods(false, signal), 'attendance-periods');
  const selected = periods.data?.find(row => row.id === periodId)
    || periods.data?.find(row => row.startDate <= vietnamDate()) || periods.data?.[0];
  const monthly = useResource(signal => hrmApi.timesheets(false, selected.id, { page }, signal), selected?.id + ':' + page, tab === 'monthly' && Boolean(selected));
  const reload = () => { periods.refresh(); monthly.refresh(); };

  return <div className="stack"><header className="page-head"><h1>Chấm công & Kỳ công</h1><div className="toolbar">
    <button className="button" onClick={() => setEdit({ type: 'import' })}><FileUp />Nhập lượt quẹt</button>
    <button className="button primary" onClick={() => setEdit({ type: 'period' })}><Plus />Tạo kỳ công</button>
  </div></header>
    <Tabs label="Chấm công" value={tab} onChange={value => { setTab(value); setPage(1); }} options={[['daily', 'Bảng công ngày'], ['monthly', 'Kỳ công'], ['corrections', 'Giải trình công']]}>
      {tab === 'daily' && <Panel title="Bảng công ngày" action={<input className="date-control" type="date" aria-label="Ngày xem" value={dateValue}
        onChange={event => { if (event.target.value) { setDate(event.target.value); setPage(1); } }} />}>
        <Resource resource={daily}>{rows => <><DataTable title="Bảng công ngày" rows={rows} rowKey={row => row.employeeId} columns={[
          { key: 'employeeName', label: 'Nhân viên' }, { key: 'employeeCode', label: 'Mã NV' }, { key: 'shiftCode', label: 'Ca' },
          ...[['firstInUtc', 'Vào đầu tiên'], ['lastOutUtc', 'Ra cuối cùng']].map(([key, label]) => ({ key, label, render: row => row[key] ? localClock(row[key]) : '—' })),
          { key: 'punchCount', label: 'Số lượt' },
        ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource></Panel>}
      {tab === 'corrections' && <RequestQueue kinds={['Correction']} />}
      {tab === 'monthly' && <Resource resource={periods}>{rows => !selected ? <Panel><p className="panel-body muted">Chưa có kỳ công</p></Panel> :
        <Panel title="Kỳ công" action={<Badge value={selected.status} />}>
          <div className="toolbar table-filters"><Filter choices={rows.map(row => [row.id, displayDate(row.startDate).slice(3)])} label="Kỳ công" value={selected.id}
            onChange={value => { setPeriod(value); setPage(1); }} /><span className="muted">{number(selected.standardDays)} ngày chuẩn</span>
            {selected.status === 'Open' && <><button className="button" onClick={() => setEdit({ type: 'recalculate', row: selected })}>Tính bảng công</button>
              <button className="button primary" onClick={() => setEdit({ type: 'lock', row: selected })}>Chốt công</button></>}
          </div>
          <Resource resource={monthly}>{items => <><DataTable title="Bảng công tháng" rows={items} rowKey={row => row.employeeId} columns={attendanceColumns} />
            <Pager page={page} count={items.length} onChange={setPage} /></>}</Resource>
        </Panel>}</Resource>}
    </Tabs>
    {edit?.type === 'import' && <Editor title="Nhập lượt quẹt từ máy chấm công" submit="Nhập lượt" fields={[{
      ...area('raw', 'Dữ liệu CSV hoặc JSON', false, 150000), rows: 8,
      hint: 'CSV có tiêu đề employeeCode,punchedAt,direction. Dùng thời gian ISO có múi giờ và chiều In hoặc Out.',
    }]} onSave={(values, signal) => hrmApi.importPunches({ rows: parsePunchFile(values.raw) }, signal)}
      onClose={() => setEdit(null)} onDone={daily.refresh}>
      {setField => <PunchFilePicker onRead={value => setField('raw', value)} />}
    </Editor>}
    {edit?.type === 'period' && <Editor title="Tạo kỳ công" fields={[date('startDate', 'Ngày đầu tháng'), numeric('standardDays', 'Công chuẩn', .5, 31, '.5')]}
      initial={{ startDate: stepDate(vietnamDate(), 'month', 0), standardDays: 22 }} onSave={hrmApi.createAttendancePeriod}
      onClose={() => setEdit(null)} onDone={id => { setPeriod(id); setTab('monthly'); reload(); }} />}
    {edit?.row && <Editor title={edit.type === 'lock' ? 'Chốt kỳ công' : 'Tính lại bảng công'} drawer={false} fields={[]}
      submit={edit.type === 'lock' ? 'Chốt công' : 'Tính bảng công'} onSave={(_, signal) => (edit.type === 'lock' ? hrmApi.lockAttendance : hrmApi.recalculate)(edit.row.id, { expectedRevision: edit.row.revision }, signal)}
      onClose={() => setEdit(null)} onDone={reload}>
      <p>{edit.type === 'lock' ? 'Sau khi chốt, phân ca, lượt quẹt và đơn ảnh hưởng bảng công của kỳ này sẽ được khóa.' : 'Tổng hợp lượt quẹt và đơn đã duyệt theo ca được phân.'}</p>
    </Editor>}
  </div>;
}

function PunchFilePicker({ onRead }) {
  const [error, setError] = useState('');
  return <>
    <input className="punch-file" type="file" accept=".csv,.json,text/csv,application/json" aria-label="Chọn tệp lượt quẹt"
      onChange={async event => {
        const field = event.currentTarget;
        const file = field.files?.[0];
        if (!file) return;
        setError('');
        if (file.size > 150000) { setError('Chọn tệp tối đa 150 KB.'); return; }
        try {
          const content = await file.text();
          if (field.files?.[0] === file) onRead(content);
        } catch {
          setError('Không đọc được tệp đã chọn.');
        }
      }} />
    {error && <p className="error" role="alert">{error}</p>}
  </>;
}

export function parsePunchFile(raw) {
  const source = raw.trim();
  if (source.startsWith('[')) {
    const rows = JSON.parse(source);
    if (!Array.isArray(rows) || !rows.length || rows.length > 500) throw new Error('Tệp phải có từ 1 đến 500 lượt quẹt.');
    return rows;
  }
  const lines = source.split(/\r?\n/).filter(Boolean);
  if (lines[0]?.toLowerCase().replace(/\s/g, '') === 'employeecode,punchedat,direction') lines.shift();
  if (!lines.length || lines.length > 500) throw new Error('Tệp phải có từ 1 đến 500 lượt quẹt.');
  return lines.map((line, index) => {
    const values = line.split(',').map(value => value.trim().replace(/^"|"$/g, ''));
    if (values.length !== 3 || !values[0] || !/(?:Z|[+-]\d{2}:\d{2})$/i.test(values[1]) || !['In', 'Out'].includes(values[2]))
      throw new Error('Dòng ' + (index + 1) + ' thiếu mã nhân viên, múi giờ hoặc chiều vào/ra.');
    const [employeeCode, punchedAt, direction] = values;
    return { employeeCode, punchedAt, direction };
  });
}
