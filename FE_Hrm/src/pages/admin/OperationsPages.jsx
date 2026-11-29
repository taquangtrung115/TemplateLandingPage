import { useState } from 'react';
import { Plus } from 'lucide-react';
import { useSearchParams } from 'react-router-dom';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { clockText, displayDate, localClock, money, number, vietnamDate } from '../../utils/dates';
import { area, check, date, Editor, employeePicker, numeric, optionsFor, optionsOf, select, text } from '../../components/Fields';
import LeaveSettings from './LeaveSettings';
import { Badge, Filter, Pager, Panel, Resource } from '../../components/Primitives';
import DataTable from '../../components/DataTable';
import Tabs from '../../components/Tabs';

const states = ['Pending', 'Approved', 'Rejected', 'Disbursed', 'Cancelled'].map(key => [key, vi.statuses[key]]);
const deadlines = [['Overdue', 'Đã quá hạn'], ['DueSoon', 'Đến hạn trong 24 giờ']];
function DueDate({ row }) {
  if (!row.approvalDueAtUtc) return '—';
  const instant = new Date(row.approvalDueAtUtc);
  return <time className={row.approvalOverdue ? 'error' : undefined} dateTime={row.approvalDueAtUtc}>
    {row.approvalOverdue && 'Quá hạn · '}{localClock(instant)} {displayDate(vietnamDate(instant))}
  </time>;
}
const requestTitles = { leaves: 'Phép & Tăng ca', trips: 'Công tác & Điều xe', welfare: 'Phúc lợi & Hiếu hỉ' };
const tabsForMode = { leaves: ['All', 'Leave', 'Overtime', 'Balances', 'LeaveSettings'], trips: ['Trip', 'Vehicle', 'Fleet'], welfare: ['Welfare', 'Policies'] };
const kindLabel = key => vi.requestKinds[key] || ({ All: 'Tất cả đơn', Balances: 'Quỹ phép', Fleet: 'Danh mục xe', Policies: 'Chính sách phúc lợi', LeaveSettings: 'Chính sách & duyệt' })[key];

export function RequestsAdminPage({ mode }) {
  const tabs = tabsForMode[mode];
  const [tab, setTab] = useState(tabs[0]);
  return <div className="stack"><header className="page-head"><h1>{requestTitles[mode]}</h1></header>
    <Tabs label={requestTitles[mode]} value={tab} onChange={setTab} options={tabs.map(key => [key, kindLabel(key)])}>
      {tab === 'Fleet' ? <Fleet /> : tab === 'Balances' ? <LeaveBalances /> : tab === 'Policies' ? <WelfarePolicies />
        : tab === 'LeaveSettings' ? <LeaveSettings /> : <RequestQueue key={tab} kinds={[tab]} />}
    </Tabs>
  </div>;
}

export function RequestQueue({ kinds, assigned = false }) {
  const [params] = useSearchParams();
  const [kind, setKind] = useState(kinds[0]);
  const [status, setStatus] = useState(() => states.some(([key]) => key === params.get('status')) ? params.get('status') : '');
  const [deadline, setDeadline] = useState('');
  const [page, setPage] = useState(1);
  const [review, setReview] = useState(null);
  const [reassign, setReassign] = useState(null);
  const [proxy, setProxy] = useState(false);
  const policy = useResource(hrmApi.leavePolicy, 'proxy-policy', !assigned);
  const requests = useResource(signal => assigned ? hrmApi.assignedApprovals({ page, deadline: deadline || undefined }, signal)
    : hrmApi.requests(false, { kind: kind === 'All' ? undefined : kind, status: status || undefined, page, deadline: deadline || undefined }, signal),
    [kind, status, page, deadline].join(':'));
  const paying = review?.status === 'Approved' && ['Cash', 'Agency'].includes(review.payoutMode);
  const canUpdate = (review?.status === 'Pending' && (assigned || !review.waitingForAssignedApprover)) || paying;
  function reviewFields(values) {
    if (!canUpdate) return [];
    const fields = paying ? [] : [select('decision', 'Quyết định', states.filter(([key]) => key === 'Approved' || key === 'Rejected'))];
    if (!assigned && review.approvalStage === 'HR duyệt cuối' && values.decision === 'Approved' && ['Sickness', 'Maternity'].includes(review.benefitType)) {
      fields.push(numeric('insuranceReferenceSalary', review.benefitType === 'Maternity' ? 'Bình quân lương đóng BHXH 6 tháng (₫)' : 'Lương đóng BHXH tháng trước (₫)', 1));
      if (review.benefitType === 'Maternity') fields.push(numeric('childCount', 'Số con khi sinh', 1, 5));
    }
    return [...fields, area('note', 'Ghi chú xử lý', true)];
  }
  return <Panel title={assigned ? 'Đơn chờ bạn duyệt' : kindLabel(kind)}
    action={!assigned && policy.data?.allowProxyRequests && <button className="button small" onClick={() => setProxy(true)}><Plus />Đăng ký hộ</button>}>
    <div className="toolbar table-filters">
    {kinds.length > 1 && <Filter label="Loại đơn" value={kind} choices={kinds.map(key => [key, kindLabel(key)])} onChange={value => { setKind(value); setPage(1); }} />}
    {!assigned && <Filter label="Trạng thái" value={status} all="Tất cả trạng thái" choices={states} onChange={value => { setStatus(value); setDeadline(''); setPage(1); }} />}
    <Filter label="Hạn duyệt" value={deadline} all="Tất cả thời hạn" choices={deadlines} onChange={value => {
      setDeadline(value);
      if (value) setStatus('Pending');
      setPage(1);
    }} />
  </div><Resource resource={requests}>{rows => <><DataTable title={assigned ? 'Đơn chờ bạn duyệt' : kindLabel(kind)} rows={rows} columns={[
    { key: 'subject', label: 'Tiêu đề', render: row => <button className="text-link" onClick={() => setReview(row)}>{row.subject}</button> },
    { key: 'employeeName', label: 'Nhân viên' },
    ...(kind === 'All' ? [{ key: 'kind', label: 'Loại đơn', render: row => kindLabel(row.kind) }] : []),
    { key: 'startDate', label: 'Thời gian', render: row => displayDate(row.startDate) + (row.endDate !== row.startDate ? ' – ' + displayDate(row.endDate) : '') },
    { key: 'quantity', label: 'Số lượng', render: row => row.quantity ? number(row.quantity) : '—' },
    { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
    { key: 'approvalStage', label: 'Cấp duyệt', render: row => row.approvalStage || '—' },
    { key: 'approvalDueAtUtc', label: 'Hạn duyệt', render: row => <DueDate row={row} /> },
    { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setReview(row)}>{row.status === 'Pending' && (assigned || !row.waitingForAssignedApprover) ? 'Xử lý' : 'Chi tiết'}</button> },
  ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource>
    {review && <Editor title={review.subject} fields={reviewFields}
      initial={{ decision: paying ? 'Disbursed' : 'Approved' }} submit={paying ? 'Ghi nhận đã chi' : canUpdate ? 'Xác nhận' : 'Đóng'}
      onClose={() => setReview(null)} onDone={requests.refresh}
      onSave={(values, signal) => canUpdate ? (assigned ? hrmApi.reviewAssigned : hrmApi.reviewRequest)(review.id,
        { ...values, expectedRevision: review.revision }, signal) : Promise.resolve()}>
      <dl className="detail-grid compact"><dt>Nhân viên</dt><dd>{review.employeeName}</dd><dt>Thời gian</dt><dd>{displayDate(review.startDate)} – {displayDate(review.endDate)}
        {review.startTime && ' · ' + clockText(review.startTime) + '–' + clockText(review.endTime)}</dd><dt>Nội dung</dt><dd>{review.note || '—'}</dd>
        {review.benefitType && <><dt>Chế độ</dt><dd>{vi.benefitTypes[review.benefitType]}</dd></>}
        {review.approvedAmount != null && <><dt>{review.kind === 'Insurance' ? 'Mức hưởng tính theo hồ sơ' : 'Mức chi đã duyệt'}</dt><dd>{money(review.approvedAmount)}</dd></>}
        {review.payoutMode && <><dt>Cách chi</dt><dd>{vi.payouts[review.payoutMode]}</dd></>}
        {review.submittedByUserId && <><dt>Nguồn đơn</dt><dd>HR đăng ký hộ</dd></>}
        {review.approvalStage && <><dt>Cấp hiện tại</dt><dd>{review.approvalStage}</dd></>}
        {review.approvalDueAtUtc && <><dt>Hạn duyệt</dt><dd><DueDate row={review} /></dd></>}
        {review.reviewNote && <><dt>Kết quả</dt><dd>{review.reviewNote}</dd></>}</dl>
      {!!review.approvalHistory?.length && <ul>{review.approvalHistory.map((entry, i) =>
        <li key={i}>{entry.stage} · {entry.decision === 'Reassigned' ? 'Chuyển người duyệt' : vi.statuses[entry.decision]}{entry.note && ' · ' + entry.note}</li>)}</ul>}
      {!assigned && review.waitingForAssignedApprover && <button className="button" type="button" onClick={() => {
        setReassign(review);
        setReview(null);
      }}>Chuyển người duyệt</button>}
    </Editor>}
    {reassign && <ReassignApproval row={reassign} onClose={() => setReassign(null)} onDone={requests.refresh} />}
    {proxy && <ProxyRequest kind={kind} onClose={() => setProxy(false)} onDone={requests.refresh} />}
  </Panel>;
}

function ReassignApproval({ row, onClose, onDone }) {
  const employees = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'reassign-employees');
  return <Editor title="Chuyển người duyệt hiện tại" submit="Chuyển người duyệt"
    fields={[employeePicker('employeeId', 'Người duyệt mới',
      employees.data?.filter(employee => employee.id !== row.employeeId && employee.userId && employee.status !== 'Terminated')),
      area('reason', 'Lý do chuyển người duyệt')]}
    onSave={(values, signal) => hrmApi.reassignApproval(row.id, { ...values, expectedRevision: row.revision }, signal)}
    onClose={onClose} onDone={onDone} />;
}

function ProxyRequest({ kind, onClose, onDone }) {
  const people = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'proxy-employee');
  const vehicles = useResource(signal => hrmApi.vehicles(false, signal), 'proxy-vehicles');
  const policies = useResource(signal => hrmApi.benefitPolicies(false, signal), 'proxy-welfare');
  return <Editor title="Đăng ký hộ nhân viên" submit="Gửi đơn" initial={{ kind: kind === 'All' ? 'Leave' : kind,
    leaveType: 'Annual', startDate: vietnamDate(), endDate: vietnamDate(), quantity: 0 }}
    fields={values => [
      employeePicker('employeeId', 'Nhân viên', people.data?.filter(row => row.status !== 'Terminated')),
      select('kind', 'Loại đơn', optionsOf(vi.requestKinds)), text('subject', 'Tiêu đề'),
      ...(values.kind === 'Leave' ? [select('leaveType', 'Loại phép', [['Annual', 'Phép năm'], ['Compensatory', 'Phép bù']])] : []),
      date('startDate', 'Từ ngày'),
      ...(!['Welfare', 'Correction', 'Overtime'].includes(values.kind) ? [date('endDate', 'Đến ngày')] : []),
      ...(['Vehicle', 'Correction', 'Overtime'].includes(values.kind)
        ? [text('startTime', 'Giờ bắt đầu', false, { type: 'time' }), text('endTime', 'Giờ kết thúc', false, { type: 'time' })] : []),
      ...(values.kind === 'Vehicle' ? [select('vehicleId', 'Xe', optionsFor(vehicles.data?.filter(row => row.isActive)))] : []),
      ...(values.kind === 'Welfare' ? [select('benefitPolicyId', 'Chính sách', optionsFor(policies.data?.filter(row => row.isActive)))] : []),
      ...(values.kind === 'Insurance' ? [select('benefitType', 'Chế độ BHXH', optionsOf(vi.benefitTypes)),
        ...(values.benefitType === 'Maternity' ? [] : [numeric('quantity', 'Số ngày đề nghị', .5, 366, '.5')])] : []),
      area('note', 'Nội dung', true),
    ]}
    onSave={({ employeeId, ...values }, signal) => hrmApi.submitForEmployee(employeeId,
      { ...values, endDate: ['Welfare', 'Correction', 'Overtime'].includes(values.kind) ? values.startDate : values.endDate }, signal)}
    onClose={onClose} onDone={onDone} />;
}

function Fleet() {
  const [edit, setEdit] = useState(null);
  const vehicles = useResource(signal => hrmApi.vehicles(false, signal), 'vehicles');
  return <Panel title="Danh mục xe" action={<button className="button small" onClick={() => setEdit({ isActive: true, seats: 4 })}><Plus />Thêm xe</button>}>
    <Resource resource={vehicles}>{rows => <DataTable title="Danh mục xe" rows={rows} columns={[
      { key: 'code', label: 'Biển số' }, { key: 'name', label: 'Tên xe' }, { key: 'seats', label: 'Số ghế' },
      { key: 'isActive', label: 'Trạng thái', render: row => row.isActive ? 'Hoạt động' : 'Tạm dừng' },
      { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit(row)}>Sửa</button> },
    ]} />}</Resource>
    {edit && <Editor title={edit.id ? 'Sửa thông tin xe' : 'Thêm xe'} fields={[text('code', 'Biển số', false, { maxLength: 80 }), text('name', 'Tên xe'),
      numeric('seats', 'Số ghế', 1, 100), check('isActive', 'Đang hoạt động')]} initial={edit}
      onSave={(values, signal) => hrmApi.saveVehicle(edit.id, { ...values, expectedRevision: edit.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={vehicles.refresh} />}
  </Panel>;
}

function LeaveBalances() {
  const policy = useResource(hrmApi.leavePolicy, 'balance-leave-policy');
  const [selectedYear, setYear] = useState(null);
  const year = selectedYear ?? policy.data?.currentLeaveYear ?? Number(vietnamDate().slice(0, 4));
  const [page, setPage] = useState(1);
  const [edit, setEdit] = useState(null);
  const people = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'balance-employees');
  const balances = useResource(signal => hrmApi.balances({ year, page }, signal), year + ':' + page);
  const getName = id => people.data?.find(row => row.id === id)?.fullName || id;
  return <Panel title="Quỹ phép" action={<button className="button small" onClick={() => setEdit({ entitledDays: 12, compensatoryEntitledDays: 0 })}><Plus />Thiết lập quỹ</button>}>
    <div className="toolbar table-filters"><label>Năm <input className="date-control year-input" type="number" min="1900" max="2100" aria-label="Năm phép" value={year}
      onChange={event => { const value = Number(event.target.value); if (value >= 1900 && value <= 2100) { setYear(value); setPage(1); } }} /></label></div>
    <Resource resource={balances}>{rows => <><DataTable title="Quỹ phép năm" rows={rows} rowKey={row => row.employeeId} columns={[
      { key: 'employeeId', label: 'Nhân viên', sort: row => getName(row.employeeId), render: row => getName(row.employeeId) },
      { key: 'entitledDays', label: 'Phép năm' }, { key: 'usedDays', label: 'Phép năm đã dùng' },
      { key: 'remaining', label: 'Phép năm còn', sort: row => row.entitledDays - row.usedDays, render: row => number(row.entitledDays - row.usedDays) },
      { key: 'compensatoryEntitledDays', label: 'Phép bù' }, { key: 'compensatoryUsedDays', label: 'Phép bù đã dùng' },
      { key: 'compensatoryRemaining', label: 'Phép bù còn', sort: row => (row.compensatoryEntitledDays ?? 0) - (row.compensatoryUsedDays ?? 0),
        render: row => number((row.compensatoryEntitledDays ?? 0) - (row.compensatoryUsedDays ?? 0)) },
      { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit(row)}>Sửa quỹ</button> },
    ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource>
    {edit && <Editor title="Thiết lập quỹ phép" fields={[
      ...(!edit.employeeId ? [employeePicker('employeeId', 'Nhân viên', people.data?.filter(row => row.status !== 'Terminated'))] : []),
      numeric('entitledDays', 'Số ngày phép năm', 0, 366, '.5'), numeric('compensatoryEntitledDays', 'Số ngày phép bù', 0, 366, '.5')
    ]} initial={{ compensatoryEntitledDays: 0, ...edit }}
      onSave={(values, signal) => hrmApi.saveBalance(values.employeeId, { year, entitledDays: values.entitledDays,
        compensatoryEntitledDays: values.compensatoryEntitledDays, expectedRevision: edit.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={balances.refresh} />}
  </Panel>;
}

function WelfarePolicies() {
  const [edit, setEdit] = useState(null);
  const data = useResource(signal => hrmApi.benefitPolicies(false, signal), 'welfare-policies');
  return <Panel title="Chính sách phúc lợi" action={<button className="button small" onClick={() => setEdit({ isActive: true, payoutMode: 'Cash' })}><Plus />Thêm chế độ</button>}>
    <Resource resource={data}>{rows => <DataTable title="Chế độ phúc lợi" rows={rows} columns={[
      { key: 'name', label: 'Chế độ' }, { key: 'code', label: 'Mã' }, { key: 'amount', label: 'Mức chi', render: row => money(row.amount) },
      { key: 'payoutMode', label: 'Cách chi trả', render: row => vi.payouts[row.payoutMode] },
      { key: 'isActive', label: 'Trạng thái', render: row => row.isActive ? 'Hoạt động' : 'Tạm dừng' },
      { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit(row)}>Sửa</button> },
    ]} />}</Resource>
    {edit && <Editor title="Chế độ phúc lợi" fields={[text('code', 'Mã', false, { maxLength: 80 }), text('name', 'Tên chế độ'),
      numeric('amount', 'Mức chi (₫)', 1), select('payoutMode', 'Cách chi trả', optionsOf(vi.payouts).filter(([key]) => key !== 'Agency')),
      check('isTaxExempt', 'Miễn thuế TNCN theo chính sách đã đối chiếu'), check('isActive', 'Đang áp dụng')]} initial={edit}
      onSave={(values, signal) => hrmApi.saveBenefitPolicy(edit.id, { ...values, expectedRevision: edit.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={data.refresh} />}
  </Panel>;
}

function InsuranceContributions() {
  const [periodId, setPeriod] = useState('');
  const [page, setPage] = useState(1);
  const periods = useResource(hrmApi.payrollPeriods, 'insurance-payroll');
  const selected = periods.data?.find(row => row.id === periodId)
    || periods.data?.find(row => row.status !== 'Draft' && row.payDate <= vietnamDate()) || periods.data?.[0];
  const contributions = useResource(signal => hrmApi.insuranceContributions(selected.id, { page }, signal), selected?.id + ':' + page, Boolean(selected));
  return <Panel title="Bảng đóng bảo hiểm theo kỳ lương">
    <Resource resource={periods}>{rows => rows.length ? <div className="toolbar table-filters">
      <Filter label="Kỳ lương" value={selected?.id} choices={rows.map(row => [row.id, displayDate(row.payDate)])}
        onChange={value => { setPeriod(value); setPage(1); }} /><Badge value={selected.status} />
    </div> : <p className="panel-body muted">Chưa có kỳ lương đã tính</p>}</Resource>
    <Resource resource={contributions}>{rows => <><DataTable title="Bảng đóng bảo hiểm" rows={rows} columns={[
      { key: 'employeeName', label: 'Nhân viên' }, { key: 'employeeCode', label: 'Mã NV' },
      ...[['insuranceBase', 'Căn cứ BHXH'], ['employeeSocial', 'BHXH NLĐ'], ['employeeHealth', 'BHYT NLĐ'],
        ['employeeUnemployment', 'BHTN NLĐ'], ['employerInsurance', 'BH doanh nghiệp'], ['unionFee', 'Kinh phí công đoàn']]
        .map(([key, label]) => ({ key, label, render: row => money(row[key]) })),
      { key: 'isSuspended', label: 'Tạm ngưng đóng', render: row => row.isSuspended ? 'Có' : '—' },
    ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource>
  </Panel>;
}

const declarationActions = {
  IncreaseNew: 'Báo tăng mới', IncreaseReturn: 'Báo tăng trở lại', DecreaseResign: 'Báo giảm nghỉ việc',
  DecreaseMaternity: 'Báo giảm thai sản', DecreaseUnpaid14Days: 'Báo giảm từ 14 ngày không lương', SalaryAdjustment: 'Điều chỉnh lương',
};
const declarationStatuses = { Draft: ['Submitted'], Submitted: ['Accepted', 'Rejected'], Rejected: ['Draft'] };

function InsuranceDeclarations() {
  const [page, setPage] = useState(1);
  const [edit, setEdit] = useState(null);
  const [year, setYear] = useState(Number(vietnamDate().slice(0, 4)));
  const [feedback, setFeedback] = useState('');
  const rows = useResource(signal => hrmApi.declarations({ year, page }, signal), year + ':' + page);
  const periods = useResource(signal => hrmApi.attendancePeriods(false, signal), 'declaration-periods', edit?.kind === 'suggest');
  const people = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'declaration-employees', edit?.kind === 'record');
  const update = () => { rows.refresh(); setEdit(null); };
  return <Panel title="Biến động bảo hiểm D02-LT" action={<div className="toolbar">
    <button className="button small" onClick={() => { setFeedback(''); setEdit({ kind: 'suggest' }); }}>Gợi ý báo giảm</button>
    <button className="button small primary" onClick={() => setEdit({ kind: 'record' })}><Plus />Thêm biến động</button>
  </div>}>
    <div className="toolbar table-filters"><Filter label="Năm hiệu lực" value={year}
      choices={Array.from({ length: 8 }, (_, index) => { const value = Number(vietnamDate().slice(0, 4)) - 4 + index; return [value, value]; })}
      onChange={value => { setYear(Number(value)); setPage(1); }} /></div>
    {feedback && <p className="success-note panel-body" role="status">{feedback}</p>}
    <Resource resource={rows}>{items => <><DataTable title="Biến động bảo hiểm" rows={items} columns={[
      { key: 'employeeName', label: 'Nhân viên' }, { key: 'employeeCode', label: 'Mã' }, { key: 'effectiveDate', label: 'Ngày hiệu lực', render: row => displayDate(row.effectiveDate) },
      { key: 'action', label: 'Biến động', render: row => declarationActions[row.action] }, { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
      { key: 'operations', label: 'Thao tác', sort: false, render: row => <div className="toolbar">
        {row.status === 'Draft' && <button className="button small" onClick={() => setEdit({ kind: 'record', row })}>Sửa</button>}
        {declarationStatuses[row.status] && <button className="button small" onClick={() => setEdit({ kind: 'transition', row })}>Cập nhật trạng thái</button>}
      </div> },
    ]} /><Pager page={page} count={items.length} onChange={setPage} /></>}</Resource>
    {edit?.kind === 'record' && <Editor title="Biến động bảo hiểm" fields={[
      employeePicker('employeeId', 'Nhân viên', people.data?.filter(row => !row.isDemo)),
      date('effectiveDate', 'Ngày hiệu lực'), select('action', 'Loại biến động', optionsOf(declarationActions)),
      numeric('oldSalary', 'Lương đóng cũ (₫)'), numeric('newSalary', 'Lương đóng mới (₫)'), area('reason', 'Lý do'),
    ]} initial={edit.row || { effectiveDate: vietnamDate(), oldSalary: 0, newSalary: 0 }}
      onSave={(values, signal) => hrmApi.saveDeclaration(edit.row?.id, { ...values, expectedRevision: edit.row?.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={update} />}
    {edit?.kind === 'suggest' && <Editor title="Gợi ý báo giảm từ kỳ công" submit="Tạo bản nháp" fields={[
      select('attendancePeriodId', 'Kỳ công đã chốt', (periods.data || []).filter(row => row.status === 'Locked')
        .map(row => [row.id, displayDate(row.startDate).slice(3)])),
    ]} onSave={hrmApi.suggestDeclarations} onClose={() => setEdit(null)}
      onDone={count => { setFeedback(count ? 'Đã tạo ' + count + ' biến động nháp cần đối chiếu.' : 'Không có biến động mới trong kỳ công đã chọn.'); update(); }} />}
    {edit?.kind === 'transition' && <Editor title="Cập nhật trạng thái hồ sơ" drawer={false} fields={[
      select('status', 'Trạng thái', declarationStatuses[edit.row.status].map(key => [key, vi.statuses[key]])),
    ]} submit="Xác nhận" onSave={(values, signal) => hrmApi.declarationStatus(edit.row.id, { ...values, expectedRevision: edit.row.revision }, signal)}
      onClose={() => setEdit(null)} onDone={update}>
      <p>{edit.row.employeeName} · {declarationActions[edit.row.action]}</p><p className="muted">{edit.row.reason}</p>
    </Editor>}
  </Panel>;
}

const insuranceStates = ['NotEnrolled', 'Participating', 'Suspended', 'Stopped'].map(key => [key, vi.statuses[key]]);
export function InsurancePage() {
  const [tab, setTab] = useState('profiles');
  const [edit, setEdit] = useState(null);
  const [page, setPage] = useState(1);
  const profiles = useResource(signal => hrmApi.insurance(false, { page }, signal), 'insurance-' + page, tab === 'profiles');
  return <div className="stack"><header className="page-head"><h1>Bảo hiểm</h1></header>
    <Tabs label="Quản lý bảo hiểm" value={tab} onChange={setTab} options={[['profiles', 'Hồ sơ bảo hiểm'], ['declarations', 'Biến động D02-LT'],
      ['claims', 'Đơn hưởng chế độ'], ['contributions', 'Bảng đóng theo kỳ'], ['rules', 'Tham số đóng']]}>
      {tab === 'claims' ? <RequestQueue kinds={['Insurance']} /> : tab === 'rules' ? <Rules /> : tab === 'contributions' ? <InsuranceContributions /> :
        tab === 'declarations' ? <InsuranceDeclarations /> :
        <Panel title="Hồ sơ BHXH và BHYT"><Resource resource={profiles}>{rows => <><DataTable title="Hồ sơ bảo hiểm" rows={rows} rowKey={row => row.employeeId} columns={[
          { key: 'employeeName', label: 'Nhân viên' }, { key: 'socialInsuranceCode', label: 'Mã BHXH' },
          { key: 'healthCardNumber', label: 'Thẻ BHYT' }, { key: 'medicalFacility', label: 'Nơi khám ban đầu' },
          { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
          { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit(row)}>Cập nhật</button> },
        ]} /><Pager count={rows.length} page={page} onChange={setPage} /></>}</Resource></Panel>}
    </Tabs>
    {edit && <Editor title={'Bảo hiểm · ' + edit.employeeName} fields={[text('socialInsuranceCode', 'Mã BHXH', true, { maxLength: 80 }),
      text('healthCardNumber', 'Mã thẻ BHYT', true, { maxLength: 80 }), text('medicalFacility', 'Nơi khám ban đầu', true),
      select('status', 'Trạng thái', insuranceStates)]} initial={edit}
      onSave={(values, signal) => hrmApi.saveInsurance(edit.employeeId, { ...values, expectedRevision: edit.revision }, signal)}
      onClose={() => setEdit(null)} onDone={profiles.refresh} />}
  </div>;
}

export function CatalogsPage() {
  const [tab, setTab] = useState('shifts');
  return <div className="stack"><header className="page-head"><h1>Danh mục</h1></header>
    <Tabs label="Danh mục HRM" value={tab} onChange={setTab} options={[['shifts', 'Ca làm việc'], ['holidays', 'Ngày nghỉ'], ['rules', 'Tham số luật định']]}>
      {tab === 'rules' ? <Rules /> : <ShiftCatalog key={tab} holidays={tab === 'holidays'} />}
    </Tabs>
  </div>;
}

function ShiftCatalog({ holidays }) {
  const [edit, setEdit] = useState(null);
  const [year, setYear] = useState(Number(vietnamDate().slice(0, 4)));
  const data = useResource(signal => holidays ? hrmApi.holidays({ year }, signal) : hrmApi.shifts(signal), holidays + ':' + year);
  const title = holidays ? 'Ngày nghỉ' : 'Ca làm việc';
  const fields = holidays ? [date('holidayDate', 'Ngày nghỉ'), text('name', 'Tên ngày nghỉ')] : [
    text('code', 'Mã ca', false, { maxLength: 80 }), text('name', 'Tên ca'), text('startTime', 'Giờ bắt đầu', false, { type: 'time' }),
    text('endTime', 'Giờ kết thúc', false, { type: 'time' }), numeric('breakMinutes', 'Phút nghỉ', 0, 959),
    numeric('graceMinutes', 'Phút ân hạn', 0, 60), check('isActive', 'Đang hoạt động'),
  ];
  return <Panel title={title} action={<button className="button small" onClick={() => setEdit({ isActive: true, breakMinutes: 60, graceMinutes: 5 })}><Plus />Thêm</button>}>
    {holidays && <div className="toolbar table-filters"><label>Năm <input className="date-control year-input" type="number" min="1900" max="2100" value={year} aria-label="Năm ngày nghỉ"
      onChange={event => { if (event.target.valueAsNumber >= 1900 && event.target.valueAsNumber <= 2100) setYear(event.target.valueAsNumber); }} /></label></div>}
    <Resource resource={data}>{rows => <DataTable title={title} rows={rows} columns={[
      ...(holidays ? [{ key: 'holidayDate', label: 'Ngày', render: row => displayDate(row.holidayDate) }] : [{ key: 'code', label: 'Mã ca' }]),
      { key: 'name', label: 'Tên' },
      ...(!holidays ? [{ key: 'startTime', label: 'Giờ làm', render: row => clockText(row.startTime) + '–' + clockText(row.endTime) },
        { key: 'breakMinutes', label: 'Phút nghỉ' }, { key: 'graceMinutes', label: 'Ân hạn' }] : []),
      { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit(row)}>Sửa</button> },
    ]} />}</Resource>
    {edit && <Editor title={title} fields={fields} initial={edit}
      onSave={(values, signal) => (holidays ? hrmApi.saveHoliday : hrmApi.saveShift)(edit.id, { ...values, expectedRevision: edit.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={data.refresh} />}
  </Panel>;
}

const ruleAmounts = [['referenceWage', 'Mức tham chiếu'], ['minWage1', 'Tối thiểu vùng I'], ['minWage2', 'Tối thiểu vùng II'],
  ['minWage3', 'Tối thiểu vùng III'], ['minWage4', 'Tối thiểu vùng IV'], ['personalDeduction', 'Giảm trừ bản thân'],
  ['dependentDeduction', 'Giảm trừ người phụ thuộc'], ['flatTaxThreshold', 'Ngưỡng khấu trừ 10%']];
const ruleRates = [['employeeSocialRate', 'BHXH người lao động'], ['employeeHealthRate', 'BHYT người lao động'],
  ['employeeUnemploymentRate', 'BHTN người lao động'], ['employerSocialRate', 'BHXH doanh nghiệp'],
  ['employerHealthRate', 'BHYT doanh nghiệp'], ['employerUnemploymentRate', 'BHTN doanh nghiệp'], ['unionRate', 'Kinh phí công đoàn']];

function Rules() {
  const rules = useResource(hrmApi.rules, 'rules');
  const [edit, setEdit] = useState(null);
  return <Panel title="Tham số theo ngày hiệu lực" action={<button className="button small" onClick={() => setEdit({
    ...rules.data?.[0], id: undefined, revision: 0, name: '', effectiveFrom: vietnamDate(),
  })}><Plus />Thêm phiên bản</button>}>
    <Resource resource={rules}>{rows => <DataTable title="Tham số bảo hiểm và thuế" rows={rows} columns={[
      { key: 'name', label: 'Bộ tham số' }, { key: 'effectiveFrom', label: 'Hiệu lực', render: row => displayDate(row.effectiveFrom) },
      { key: 'referenceWage', label: 'Mức tham chiếu', render: row => money(row.referenceWage) },
      { key: 'flatTaxThreshold', label: 'Ngưỡng khấu trừ 10%', render: row => money(row.flatTaxThreshold) },
      { key: 'brackets', label: 'Biểu thuế', render: row => row.brackets.length + ' bậc', sort: row => row.brackets.length },
      { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit(row)}>Chi tiết / Sửa</button> },
    ]} />}</Resource>
    {edit && <Editor title="Tham số bảo hiểm và thuế" fields={[text('name', 'Tên bộ tham số'), date('effectiveFrom', 'Hiệu lực từ'),
      ...ruleAmounts.map(([key, label]) => numeric(key, label + ' (₫)', 1)),
      ...ruleRates.map(([key, label]) => numeric(key, label + ' (%)', 0, 100, '.001')),
      { ...area('taxBrackets', 'Biểu thuế lũy tiến', false, 1000), hint: 'Mỗi dòng gồm Ngưỡng trên (₫),Tỷ lệ (%). Dùng * cho bậc cuối.' }]}
      initial={{ ...edit, ...Object.fromEntries(ruleRates.map(([key]) => [key, edit[key] == null ? null : edit[key] * 100])),
        taxBrackets: edit.brackets?.map(row => (row.upper ?? '*') + ',' + Number((row.rate * 100).toFixed(3))).join('\n') }}
      onSave={(values, signal) => {
        const brackets = values.taxBrackets.trim().split(/\r?\n/).map(line => {
          const [upper, rate, extra] = line.split(',').map(value => value.trim());
          if (!upper || !rate || extra !== undefined || !/^\d+(?:\.\d+)?$/.test(rate) || upper !== '*' && !/^\d+$/.test(upper))
            throw new Error('Mỗi bậc cần hai giá trị: ngưỡng và tỷ lệ.');
          return { upper: upper === '*' ? null : Number(upper), rate: Number(rate) / 100 };
        });
        return hrmApi.saveRule(edit.id, { ...values, ...Object.fromEntries(ruleRates.map(([key]) => [key, Number((values[key] / 100).toFixed(5))])),
          brackets, expectedRevision: edit.revision || 0 }, signal);
      }} onClose={() => setEdit(null)} onDone={rules.refresh} />}
  </Panel>;
}
