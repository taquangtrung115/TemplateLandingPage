import { useEffect, useRef, useState } from 'react';
import { CalendarDays, ChevronRight, Crosshair, LogIn, LogOut, MapPin, Plus, ShieldCheck, Wallet } from 'lucide-react';
import { Link, useSearchParams } from 'react-router-dom';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { paths } from '../../routes';
import { clockText, displayDate, localClock, money, number, stepDate, vietnamDate } from '../../utils/dates';
import { readScores, scoreFields, scoreValues } from '../../utils/appraisal-scorecard';
import DataTable from '../../components/DataTable';
import { Avatar, Badge, Filter, Pager, Panel, Resource } from '../../components/Primitives';
import { area, check, date, Editor, numeric, optionsFor, optionsOf, select, text, useAction } from '../../components/Fields';
import TimelinePage from '../TimelinePage';
import { attendanceColumns } from '../admin/AttendancePage';
import { PayslipDialog, PayslipTable } from '../admin/PayrollPage';
import { RequestQueue } from '../admin/OperationsPages';

const useOverview = () => useResource(hrmApi.overview, 'self-overview');
const overnightRequestKinds = ['Overtime', 'Correction'];

export function SelfHomePage() {
  const overview = useOverview();
  return <div className="stack"><header className="page-head"><h1>Tổng quan cá nhân</h1><Link className="button primary" to={paths.checkIn}><MapPin />Chấm công GPS</Link></header>
    <Resource resource={overview}>{row => <>
      <Panel><div className="self-hero"><Avatar name={row.name} /><div><h2>{row.name}</h2><p className="muted">{row.employeeCode} · {row.branch}</p></div></div></Panel>
      <div className="three-grid">
        <Panel title="Ca làm hôm nay"><div className="panel-body"><strong className="digits large">{row.shift || 'Chưa phân ca'}</strong><p>{row.shift && clockText(row.startTime) + '–' + clockText(row.endTime)}</p>
          <Link className="text-link" to={paths.schedule}>Lịch làm<ChevronRight size={16} /></Link></div></Panel>
        <Panel title="Phép còn lại"><div className="panel-body"><strong className="digits large">{row.leaveRemaining === null ? '—' : number(row.leaveRemaining) + ' ngày'}</strong>
          <p className="muted">Phép năm {row.today.slice(0, 4)} · Phép bù {row.compensatoryLeaveRemaining == null ? '—' : number(row.compensatoryLeaveRemaining) + ' ngày'}</p>
          <Link className="text-link" to={paths.requests + '?kind=Leave'}>Tạo đơn phép<ChevronRight size={16} /></Link></div></Panel>
        <Panel title="Lương & Bảo hiểm"><div className="panel-body"><Wallet /><p className="muted">Phiếu lương đã công bố và thông tin bảo hiểm của bạn.</p>
          <Link className="text-link" to={paths.payslips}>Mở phiếu lương<ChevronRight size={16} /></Link></div></Panel>
      </div>
    </>}</Resource>
  </div>;
}

export function CheckInPage() {
  const overview = useOverview();
  return <div className="stack"><header className="page-head"><div><div className="section-meta"><MapPin size={15} />Chấm công cá nhân</div><h1>Trạm chấm công GPS</h1></div>
    <Link className="button" to={paths.requests + '?kind=Correction'}>Gửi giải trình</Link></header>
    <Resource resource={overview}>{row => <div className="split-grid">
      <CheckInStation row={row} reload={overview.refresh} />
      <Panel title="Nhật ký chấm công hôm nay"><div className="panel-body stack">{row.punches.map(punch => <div className="punch-row" key={punch.id}>
        <span className={'punch-mark ' + (punch.direction === 'Out' ? 'off' : '')}>{punch.direction === 'In' ? <LogIn /> : <LogOut />}</span>
        <div><strong>{vi.statuses[punch.direction]}</strong><p className="muted">{{ GPS: 'GPS', CardImport: 'Máy chấm công', Correction: 'Đã giải trình', CorrectionOverride: 'Giờ đã hiệu chỉnh' }[punch.source] || punch.source}
          {punch.distanceMeters != null && ' · ' + number(punch.distanceMeters) + ' m'}</p></div><span className="digits">{localClock(punch.punchedAtUtc)}</span>
      </div>)}{!row.punches.length && <p className="muted">Chưa có lượt chấm công hôm nay</p>}</div></Panel>
    </div>}</Resource>
  </div>;
}

function CheckInStation({ row, reload }) {
  const [clock, setClock] = useState(() => new Date());
  const [location, setLocation] = useState(null);
  const [message, setMessage] = useState('');
  const last = row.punches[0];
  const direction = last?.direction === 'In' ? 'Out' : 'In';
  const requestId = useRef(null);
  const action = useAction(result => {
    requestId.current = null;
    setLocation(null);
    setMessage('Đã ghi nhận ' + vi.statuses[result.direction].toLocaleLowerCase('vi') + ' lúc ' + localClock(result.punchedAtUtc) + '.');
    reload();
  });
  const position = useAction(setLocation);
  const configured = row.latitude != null && row.longitude != null;
  const distance = location && configured ? distanceMeters(location.latitude, location.longitude, row.latitude, row.longitude) : null;
  const inside = distance !== null && distance + location.accuracyMeters <= row.radius && location.accuracyMeters <= Math.min(row.radius / 2, 100);

  useEffect(() => { const timer = setInterval(() => setClock(new Date()), 1000); return () => clearInterval(timer); }, []);
  function getPosition(signal) {
    if (!navigator.geolocation) return Promise.reject(new Error('Trình duyệt chưa hỗ trợ GPS. Hãy gửi giải trình.'));
    return new Promise((resolve, reject) => navigator.geolocation.getCurrentPosition(result => {
      if (!signal.aborted) resolve({ latitude: result.coords.latitude, longitude: result.coords.longitude, accuracyMeters: result.coords.accuracy });
      else reject(new DOMException('Đã hủy', 'AbortError'));
    }, error => reject(new Error(error.code === 1 ? 'Chưa được cấp quyền vị trí. Kiểm tra cài đặt trình duyệt hoặc mở HRM trong tab riêng.' : 'Chưa lấy được vị trí. Hãy thử lại.')),
    { enableHighAccuracy: true, maximumAge: 0, timeout: 12000 }));
  }

  const time = new Intl.DateTimeFormat('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' }).format(clock);
  return <Panel title={row.branch}><div className="panel-body stack">
    <div className="station-time"><span className="digits">{time}</span><small><CalendarDays size={15} />{displayDate(row.today)} · {row.shift ? row.shift + ' ' + clockText(row.startTime) + '–' + clockText(row.endTime) : 'Chưa phân ca'}</small></div>
    <div className={'geo-card ' + (distance === null ? '' : inside ? 'inside' : 'outside')}>
      <span className="geo-radar"><Crosshair size={25} /></span><div><h3>Vùng chấm công</h3>
        <p className="muted">{!configured ? 'Chi nhánh chưa cấu hình điểm GPS' : distance === null ? 'Bán kính cho phép ' + row.radius + ' m'
          : 'Cách điểm chấm công ' + number(Math.round(distance)) + ' m · GPS ±' + number(Math.round(location.accuracyMeters)) + ' m'}</p>
        {distance !== null && <strong>{inside ? 'Trong vùng cho phép' : 'Ngoài vùng hoặc độ chính xác GPS thấp'}</strong>}</div>
    </div>
    {message && <p role="status" className="success-note">{message}</p>}
    {(position.error || action.error) && <p className="error" role="alert">{action.error || position.error}</p>}
    <div className="toolbar">
      <button className="button" disabled={!configured || position.pending || action.pending} onClick={() => { setLocation(null); void position.run(getPosition); }}><Crosshair />{position.pending ? 'Đang định vị…' : 'Kiểm tra vị trí'}</button>
      <button className="button primary" disabled={!inside || action.pending || position.pending} onClick={() => void action.run(async signal => {
        const live = await getPosition(signal);
        requestId.current ??= crypto.randomUUID();
        return hrmApi.punch({ requestId: requestId.current, direction, ...live }, signal);
      })}>{direction === 'In' ? <LogIn /> : <LogOut />}{action.pending ? 'Đang ghi nhận…' : 'Chấm công ' + vi.statuses[direction].toLocaleLowerCase('vi')}</button>
    </div>
  </div></Panel>;
}

export function distanceMeters(latitude, longitude, zoneLatitude, zoneLongitude) {
  const radians = Math.PI / 180;
  const relative = Math.sin((zoneLatitude - latitude) * radians / 2) ** 2
    + Math.cos(latitude * radians) * Math.cos(zoneLatitude * radians) * Math.sin((zoneLongitude - longitude) * radians / 2) ** 2;
  return 12742017.6 * Math.asin(Math.sqrt(Math.min(1, relative)));
}

export function SelfSchedulePage() {
  const [id, setId] = useState('');
  const periods = useResource(signal => hrmApi.attendancePeriods(true, signal), 'self-periods');
  const current = periods.data?.find(row => row.id === id && row.status === 'Locked') || periods.data?.find(row => row.status === 'Locked');
  const sheet = useResource(signal => hrmApi.timesheets(true, current.id, {}, signal), current?.id, Boolean(current));
  const confirm = useAction(sheet.refresh);
  return <div className="stack"><TimelinePage self />
    <Panel title="Xác nhận bảng công tháng"><Resource resource={periods}>{rows => !current ? <p className="panel-body muted">Chưa có kỳ công đã chốt</p> : <>
      <div className="toolbar table-filters"><Filter label="Kỳ công" value={current.id} choices={rows.filter(row => row.status === 'Locked')
        .map(row => [row.id, displayDate(row.startDate).slice(3)])} onChange={setId} />
        {sheet.data?.some(row => !row.confirmedAtUtc) && <button className="button primary" disabled={confirm.pending} onClick={() => void confirm.run(signal => hrmApi.confirmTimesheet(current.id, signal))}>Xác nhận công</button>}
      </div>
      {confirm.error && <p className="error" role="alert">{confirm.error}</p>}
      <Resource resource={sheet}>{items => <DataTable title="Bảng công tháng của tôi" rows={items} rowKey={row => row.employeeId} columns={attendanceColumns} />}</Resource>
    </>}</Resource></Panel>
  </div>;
}

export function SelfRequestsPage() {
  // #region State
  const [params, setParams] = useSearchParams();
  const [edit, setEdit] = useState(vi.requestKinds[params.get('kind')]
    ? { kind: params.get('kind'), benefitType: params.get('kind') === 'Insurance' && params.get('benefit') === 'Sickness' ? 'Sickness' : undefined } : null);
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('');
  const requests = useResource(signal => hrmApi.requests(true, { page, status: status || undefined }, signal), page + status);
  const vehicles = useResource(signal => hrmApi.vehicles(true, signal), 'self-vehicles', Boolean(edit && !edit.row));
  const policies = useResource(signal => hrmApi.benefitPolicies(true, signal), 'self-policies', Boolean(edit && !edit.row));
  const done = () => { setEdit(null); setParams({}); };
  // #endregion

  // #region Handlers
  function submitRequest({ endsNextDay, ...values }, signal) {
    if (overnightRequestKinds.includes(values.kind)) {
      values.endDate = endsNextDay ? stepDate(values.startDate, 'day', 1) : values.startDate;
    } else if (values.kind === 'Welfare') {
      values.endDate = values.startDate;
    }
    return hrmApi.submitRequest(values, signal);
  }
  // #endregion
  return <div className="stack"><header className="page-head"><h1>Đơn của tôi</h1><div className="toolbar">
    <button className="button" onClick={() => setEdit({ kind: 'Insurance', benefitType: 'Sickness' })}>Nghỉ ốm (BHXH)</button>
    <button className="button primary" onClick={() => setEdit({ kind: 'Leave' })}><Plus />Tạo đơn</button></div></header>
    <Panel title="Lịch sử gửi đơn"><div className="toolbar table-filters"><Filter label="Trạng thái" value={status} all="Tất cả trạng thái"
      choices={['Pending', 'Approved', 'Rejected', 'Disbursed', 'Cancelled'].map(key => [key, vi.statuses[key]])} onChange={value => { setStatus(value); setPage(1); }} /></div>
      <Resource resource={requests}>{rows => <><DataTable title="Đơn đã gửi" rows={rows} columns={[
        { key: 'subject', label: 'Tiêu đề', render: row => <button className="text-link" onClick={() => setEdit({ row })}>{row.subject}</button> },
        { key: 'kind', label: 'Loại đơn', render: row => row.kind === 'Leave'
          ? (row.leaveType === 'Compensatory' ? 'Phép bù' : 'Phép năm') : vi.requestKinds[row.kind] },
        { key: 'startDate', label: 'Từ ngày', render: row => displayDate(row.startDate) }, { key: 'endDate', label: 'Đến ngày', render: row => displayDate(row.endDate) },
        { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> }, { key: 'reviewNote', label: 'Phản hồi' },
      ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource>
    </Panel>
    <RequestQueue kinds={['All']} assigned />
    {edit && !edit.row && <Editor title="Tạo đơn" submit="Gửi đơn" initial={{ kind: edit.kind, leaveType: 'Annual', benefitType: edit.benefitType, startDate: vietnamDate(), endDate: vietnamDate(), quantity: 0 }}
      fields={values => [
        select('kind', 'Loại đơn', optionsOf(vi.requestKinds)), text('subject', 'Tiêu đề'),
        ...(values.kind === 'Leave' ? [select('leaveType', 'Loại phép', [['Annual', 'Phép năm'], ['Compensatory', 'Phép bù']])] : []),
        date('startDate', values.kind === 'Welfare' ? 'Ngày sự kiện' : overnightRequestKinds.includes(values.kind) ? vi.requestForm.workDate : 'Từ ngày'),
        ...(!['Overtime', 'Correction', 'Welfare'].includes(values.kind) ? [date('endDate', 'Đến ngày')] : []),
        ...(['Overtime', 'Correction', 'Vehicle'].includes(values.kind) ? [text('startTime', 'Giờ bắt đầu', false, { type: 'time' }), text('endTime', 'Giờ kết thúc', false, { type: 'time' })] : []),
        ...(overnightRequestKinds.includes(values.kind) ? [check('endsNextDay', vi.requestForm.endsNextDay)] : []),
        ...(values.kind === 'Vehicle' ? [select('vehicleId', 'Xe', optionsFor(vehicles.data))] : []),
        ...(values.kind === 'Welfare' ? [select('benefitPolicyId', 'Chế độ phúc lợi', (policies.data || []).map(row => [row.id, row.name + ' · ' + money(row.amount)]))] : []),
        ...(values.kind === 'Insurance' ? [select('benefitType', 'Chế độ bảo hiểm', optionsOf(vi.benefitTypes)),
          ...(values.benefitType === 'Maternity' ? [] : [numeric('quantity', 'Số ngày đề nghị', .5, 366, '.5')])] : []),
        area('note', 'Nội dung', true),
      ]}
      onSave={submitRequest}
      onClose={done} onDone={requests.refresh} />}
    {edit?.row && <Editor title={edit.row.subject} drawer={false} fields={[]} submit={canCancel(edit.row) ? 'Hủy đơn' : 'Đóng'}
      onClose={done} onDone={requests.refresh} onSave={(_, signal) => canCancel(edit.row) ? hrmApi.cancelRequest(edit.row.id, { expectedRevision: edit.row.revision }, signal) : Promise.resolve()}>
      <p><Badge value={edit.row.status} /></p><p>{edit.row.note || '—'}</p>
      {edit.row.approvedAmount != null && <p>Mức chi đã duyệt {money(edit.row.approvedAmount)} · {vi.payouts[edit.row.payoutMode]}</p>}
      {edit.row.reviewNote && <p>{edit.row.reviewNote}</p>}
    </Editor>}
  </div>;
}

function canCancel(row) {
  return row.status === 'Pending' || row.status === 'Approved' && ['Leave', 'Overtime', 'Trip', 'Vehicle'].includes(row.kind) && row.startDate > vietnamDate();
}

export function SelfPayslipsPage() {
  const [slip, setSlip] = useState(null);
  const [page, setPage] = useState(1);
  const records = useResource(signal => hrmApi.personalPayslips(null, { page }, signal), 'self-slips-' + page);
  const insurance = useResource(signal => hrmApi.insurance(true, {}, signal), 'self-insurance');
  return <div className="stack"><header className="page-head"><h1>Phiếu lương & Bảo hiểm</h1></header>
    <Panel title="Phiếu lương của tôi"><Resource resource={records}>{rows => <><PayslipTable rows={rows} onOpen={setSlip} />
      <Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource></Panel>
    <Panel title="Hồ sơ bảo hiểm" action={<ShieldCheck className="muted" size={19} />}><Resource resource={insurance}>{rows =>
      !rows.length ? <p className="panel-body muted">Chưa có hồ sơ bảo hiểm</p> : <dl className="detail-grid">
        <dt>Trạng thái</dt><dd><Badge value={rows[0].status} /></dd><dt>Mã BHXH</dt><dd>{rows[0].socialInsuranceCode || '—'}</dd>
        <dt>Mã thẻ BHYT</dt><dd>{rows[0].healthCardNumber || '—'}</dd><dt>Nơi khám ban đầu</dt><dd>{rows[0].medicalFacility || '—'}</dd>
      </dl>}</Resource></Panel>
    {slip && <PayslipDialog slip={slip} onClose={() => setSlip(null)} />}
  </div>;
}

export function SelfReviewPage() {
  const [edit, setEdit] = useState(null);
  const reviews = useResource(signal => hrmApi.reviews(true, {}, signal), 'self-appraisals');
  return <div className="stack"><header className="page-head"><h1>Tự đánh giá</h1></header>
    <Panel><Resource resource={reviews}>{rows => <DataTable title="Phiếu đánh giá của tôi" rows={rows} columns={[
      { key: 'employeeName', label: 'Nhân viên' }, { key: 'selfScore', label: 'Điểm tự đánh giá' }, { key: 'managerScore', label: 'Điểm HR' },
      { key: 'feedback', label: 'Nhận xét' }, { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
      { key: 'action', label: 'Thao tác', sort: false, render: row => row.status !== 'Finalized' && <button className="button small" onClick={() => setEdit(row)}>Tự chấm điểm</button> },
    ]} />}</Resource></Panel>
    {edit && <Editor title="Tự đánh giá" fields={scoreFields(edit.criteria, 'Điểm')} initial={{ score: edit.selfScore, ...scoreValues(edit.selfBreakdown) }}
      onSave={(values, signal) => hrmApi.selfReview(edit.id, { ...values, scores: readScores(edit.criteria, values),
        cycleId: edit.cycleId, employeeId: edit.employeeId, expectedRevision: edit.revision }, signal)}
      onClose={() => setEdit(null)} onDone={reviews.refresh} />}
  </div>;
}
