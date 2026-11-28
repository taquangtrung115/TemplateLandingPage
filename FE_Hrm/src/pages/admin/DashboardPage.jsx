import { useState } from 'react';
import { ArrowUpRight, Bell, CalendarClock, CalendarDays, Clock3, FileClock, MapPin, Plus, Search, UserRoundSearch, UsersRound } from 'lucide-react';
import { Link } from 'react-router-dom';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { paths } from '../../routes';
import { clockText, displayDate, localClock, number, weekday } from '../../utils/dates';
import DataTable from '../../components/DataTable';
import { Avatar, Badge, Filter, Panel, Resource } from '../../components/Primitives';
import { area, date, Editor, select, text } from '../../components/Fields';
import { EmployeeEditor } from './EmployeesPages';

export default function DashboardPage() {
  const [scope, setScope] = useState('week');
  const [departmentId, setDepartment] = useState('');
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [edit, setEdit] = useState(null);
  const resource = useResource(signal => hrmApi.dashboard({ chartScope: scope, departmentId: departmentId || undefined }, signal), scope + departmentId);
  const organization = useResource(hrmApi.organization, 'dashboard-org');
  const period = useResource(signal => hrmApi.attendancePeriods(false, signal), 'dashboard-period');
  const today = resource.data?.today;
  const activePeriod = period.data?.find(row => today && row.startDate <= today && row.endDate >= today);

  return <div className="stack">
    <header className="page-head"><div>
      <div className="section-meta"><CalendarDays size={15} />{today ? displayDate(today) : 'Hôm nay'}</div>
      <h1>Tổng quan nhân sự</h1>
      {activePeriod && <div className="meta-row"><Badge value={activePeriod.status} /><span>Kỳ công {displayDate(activePeriod.startDate).slice(3)} · {number(activePeriod.standardDays)} công chuẩn</span></div>}
    </div><div className="toolbar">
      <Link className="button" to={paths.checkIn}><MapPin />Chấm công</Link>
      <button className="button primary" onClick={() => setEdit('employee')}><Plus />Thêm nhân sự</button>
    </div></header>
    <div className="toolbar chart-controls">
      <Filter label="Phòng ban" value={departmentId} all="Tất cả phòng ban" choices={(organization.data?.departments || []).map(row => [row.id, row.name])} onChange={setDepartment} />
      {organization.error && <span className="muted">Chưa tải được danh mục phòng ban</span>}
      {period.error && <button className="button" onClick={period.refresh}>Tải lại kỳ công</button>}
    </div>
    <Resource resource={resource}>{data => {
      const employees = data.employees.filter(row => (!status || row.status === status) &&
        [row.fullName, row.workEmail, row.employeeCode, row.department].some(value => value.toLocaleLowerCase('vi').includes(search.trim().toLocaleLowerCase('vi'))));
      const metrics = [
        ['Nhân sự đang làm việc', data.headcount, UsersRound, 'indigo', paths.employees],
        ['Hợp đồng sắp hết hạn', data.expiringContracts, FileClock, 'amber', paths.contracts + '?expiring=30'],
        ['Nghỉ phép & Công tác hôm nay', data.awayToday, CalendarClock, 'sky', paths.leaves + '?status=Approved'],
        ['Ứng viên đang xử lý', data.activeCandidates, UserRoundSearch, 'violet', paths.recruitment + '?tab=pipeline'],
      ];
      return <div className="dashboard-grid">
        <div className="stack">
          <Panel className="analytics-panel">
            <div className="metrics">{metrics.map(([label, count, Icon, tone, url]) => <Link to={url} className="metric" key={label}>
              <span className={'metric-icon ' + tone}><Icon /></span><span className="metric-label">{label}</span>
              <strong className="metric-number digits">{number(count)}</strong><ArrowUpRight className="metric-arrow" size={15} />
            </Link>)}</div>
            <div className="chart-section"><div className="panel-head"><div><h2>Theo dõi chuyên cần</h2><p className="muted">{scope === 'month' ? 'Từ đầu tháng' : 'Số người theo từng ngày'}</p></div>
              <Filter label="Khoảng biểu đồ" value={scope} onChange={setScope} choices={ [['week', '7 ngày gần đây'], ['prev', '7 ngày trước'], ['month', 'Tháng này']] } />
            </div><AttendanceStackedChart entries={data.attendance} /></div>
          </Panel>
          <Panel title="Trạng thái nhân sự hôm nay" action={<Link to={paths.employees} className="text-link">Danh sách <ArrowUpRight size={15} /></Link>}>
            <div className="toolbar table-filters"><label className="search-input"><Search /><input aria-label="Tìm nhân viên" placeholder="Tìm nhân viên" value={search} onChange={event => setSearch(event.target.value)} /></label>
              <Filter label="Trạng thái" value={status} all="Tất cả trạng thái" choices={[...new Set(data.employees.map(row => row.status))].map(item => [item, vi.statuses[item] || item])} onChange={setStatus} /></div>
            <DataTable title="Trạng thái nhân sự hôm nay" rows={employees} columns={[
              { key: 'fullName', label: 'Nhân viên', render: row => <Link className="cell-person" to={paths.employees + '/' + row.id}><Avatar name={row.fullName} tone={row.employeeCode.length + row.fullName.length} />
                  <span><strong>{row.fullName}</strong><small>{row.position}{row.isDemo ? ' · Mẫu' : ''}</small></span></Link> },
              { key: 'department', label: 'Phòng ban' }, { key: 'shiftCode', label: 'Ca', render: row => <span className="digits">{row.shiftCode || '—'}</span> },
              { key: 'firstInUtc', label: 'Giờ vào', render: row => <span className="digits">{row.firstInUtc ? localClock(row.firstInUtc) : '—'}</span> },
              { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
            ]} />
          </Panel>
        </div>
        <div className="stack aside-panels">
          <Panel title="Lịch trình & Việc cần duyệt" action={<button className="icon-button" aria-label="Thêm lịch trình" onClick={() => setEdit('event')}><Plus /></button>}>
            <div className="event-list">
              {data.pendingRequests > 0 && <Link className="event urgency-Urgent" to={paths.leaves + '?status=Pending'}><span className="event-heading"><strong>{data.pendingRequests} đơn chờ duyệt</strong><ArrowUpRight size={14} /></span><span>Đơn nhân viên</span></Link>}
              {data.events.map(item => <article key={item.id} className={'event urgency-' + item.priority}>
                <span className="event-time digits"><Clock3 size={13} />{clockText(item.startTime)}–{clockText(item.endTime)} · {displayDate(item.eventDate).slice(0, 5)}</span>
                <strong>{item.title}</strong><span>{item.description}</span>
              </article>)}
              {!data.events.length && !data.pendingRequests && <p className="muted">Chưa có lịch trình sắp tới</p>}
            </div>
          </Panel>
          <Panel title="Bảng tin nội bộ" action={<button className="icon-button" aria-label="Đăng bản tin" onClick={() => setEdit('announcement')}><Plus /></button>}>
            <div className="news-list">{data.announcements.map(item => <article className="news" key={item.id}>
              <span className="news-icon"><Bell size={16} /></span><div><strong>{item.title}</strong><p>{item.summary}</p><small>{displayDate(item.publishedAtUtc.slice(0, 10))}{item.isDemo ? ' · Mẫu' : ''}</small></div>
            </article>)}{!data.announcements.length && <p className="muted">Chưa có bản tin</p>}</div>
          </Panel>
        </div>
      </div>;
    }}</Resource>
    {edit === 'employee' && <EmployeeEditor organization={organization} onClose={() => setEdit(null)} onDone={resource.refresh} />}
    {edit === 'event' && <Editor title="Thêm lịch trình" fields={[text('title', 'Tiêu đề'), select('priority', 'Ưu tiên', [['Routine', 'Thường'], ['Urgent', 'Ưu tiên'], ['Critical', 'Khẩn']]),
      date('eventDate', 'Ngày'), text('startTime', 'Giờ bắt đầu', false, { type: 'time' }), text('endTime', 'Giờ kết thúc', false, { type: 'time' }), area('description', 'Nội dung', true, 4000)]}
      initial={{ eventDate: today, priority: 'Routine' }} onSave={hrmApi.event} onClose={() => setEdit(null)} onDone={resource.refresh} />}
    {edit === 'announcement' && <Editor title="Đăng bản tin" fields={[text('title', 'Tiêu đề'), select('category', 'Loại', [['General', 'Nội bộ'], ['Policy', 'Chính sách'], ['Recruitment', 'Tuyển dụng'], ['Event', 'Sự kiện'], ['Welfare', 'Phúc lợi']]), area('summary', 'Nội dung')]}
      initial={{ category: 'General' }} onSave={hrmApi.announcement} onClose={() => setEdit(null)} onDone={resource.refresh} />}
  </div>;
}

const chartSeries = [['onTime', 'Đúng giờ'], ['away', 'Phép · Công tác'], ['late', 'Đi muộn']];
function AttendanceStackedChart({ entries }) {
  const max = Math.max(4, Math.ceil(Math.max(0, ...entries.map(row => row.onTime + row.away + row.late)) / 4) * 4);
  const labels = [max, max * .75, max * .5, max * .25, 0];
  return <div className="chart">
    <div className="chart-plot">
      <div className="chart-grid" aria-hidden="true">{labels.map(value => <div key={value}><span>{value}</span><i /></div>)}</div>
      <div className="chart-columns" style={{ '--columns': entries.length }}>
        {entries.map(row => {
          const label = displayDate(row.day) + ' · ' + chartSeries.map(([key, title]) => title + ' ' + row[key]).join(' · ');
          return <div className="chart-column" key={row.day}>
            <div className="chart-bar" tabIndex={0} role="img" aria-label={label}>
              <span className="chart-stack" style={{ height: Math.max(1, (row.onTime + row.away + row.late) / max * 100) + '%' }}>
                {chartSeries.filter(([key]) => row[key]).map(([key]) => <span key={key} className={'chart-segment ' + key} style={{ flexGrow: row[key] }} />)}
              </span><span className="chart-tooltip" aria-hidden="true">{label}</span>
            </div><span className="chart-day digits">{entries.length > 14 ? row.day.slice(-2) : weekday(row.day)}</span>
          </div>;
        })}
      </div>
    </div>
    <div className="chart-legend">{chartSeries.map(([key, label]) => <span key={key}><i className={key} />{label}</span>)}</div>
  </div>;
}
