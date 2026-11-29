import { useState } from 'react';
import { Calculator, Download, Plus, Printer } from 'lucide-react';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { displayDate, money, number, vietnamDate } from '../../utils/dates';
import DataTable from '../../components/DataTable';
import DialogModal from '../../components/DialogModal';
import Tabs from '../../components/Tabs';
import { date, Editor, Field, numeric, optionsOf, select, useAction } from '../../components/Fields';
import { Badge, Pager, Panel, Resource } from '../../components/Primitives';

const actions = { Calculated: ['approve', 'Duyệt kỳ lương'], Approved: ['mark-paid', 'Ghi nhận đã chi'], Paid: ['lock', 'Khóa kỳ lương'] };
const annualMoney = [['gross', 'Tổng thu nhập'], ['employeeInsurance', 'BH người lao động'], ['tax', 'Thuế TNCN'], ['net', 'Thực nhận']];

export default function PayrollPage() {
  const [tab, setTab] = useState('periods');
  const [currentId, setCurrent] = useState('');
  const [page, setPage] = useState(1);
  const [edit, setEdit] = useState(null);
  const [slip, setSlip] = useState(null);
  const periods = useResource(hrmApi.payrollPeriods, 'payroll', tab === 'periods');
  const attendance = useResource(signal => hrmApi.attendancePeriods(false, signal), 'payroll-attendance', Boolean(edit?.type === 'create'));
  const current = periods.data?.find(row => row.id === currentId)
    || periods.data?.find(row => row.status !== 'Draft' && row.payDate <= vietnamDate())
    || periods.data?.find(row => row.payDate <= vietnamDate()) || periods.data?.[0];
  const records = useResource(signal => hrmApi.payslips(current.id, { page }, signal), current?.id + ':' + page, tab === 'periods' && Boolean(current));
  const reload = () => { periods.refresh(); records.refresh(); };
  const exportAction = useAction(rows => exportPayroll(rows, current.payDate));

  return <div className="stack"><header className="page-head"><h1>Tính lương & Kỳ lương</h1>
    <button className="button primary" onClick={() => setEdit({ type: 'create' })}><Plus />Tính kỳ lương</button></header>
    <Tabs label="Tính lương" value={tab} onChange={setTab} options={[['periods', 'Kỳ lương'], ['estimate', 'Tính thử lương & BHXH']]}>
      {tab === 'estimate' ? <PayEstimator /> : <div className="stack">
        <Panel title="Các kỳ lương"><Resource resource={periods}>{rows => <DataTable title="Các kỳ lương" rows={rows} columns={[
          { key: 'payDate', label: 'Ngày trả lương', render: row => <button className="text-link" onClick={() => { setCurrent(row.id); setPage(1); }}>{displayDate(row.payDate)}</button> },
          { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
          { key: 'actions', label: 'Thao tác', sort: false, render: row => row.releaseBlockedReason
            ? <span className="muted">{row.releaseBlockedReason}</span>
            : actions[row.status] && <button className="button small" onClick={() => setEdit({ type: 'transition', row })}>{actions[row.status][1]}</button> },
        ]} />}</Resource></Panel>
        {current && <Panel title={'Bảng lương · ' + displayDate(current.payDate)} action={<button className="button small" disabled={exportAction.pending || !records.data?.length}
          onClick={() => void exportAction.run(signal => allPayslips(current.id, signal))}><Download />{exportAction.pending ? 'Đang xuất…' : 'Xuất CSV'}</button>}>
          {exportAction.error && <p className="error panel-body" role="alert">{exportAction.error}</p>}
          <Resource resource={records}>{rows => <><PayslipTable rows={rows} onOpen={setSlip} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource>
        </Panel>}
      </div>}
    </Tabs>
    {edit?.type === 'create' && <Editor title="Tính kỳ lương từ kỳ công đã chốt" fields={[
      select('attendancePeriodId', 'Kỳ công', (attendance.data || []).filter(row => row.status === 'Locked').map(row => [row.id, displayDate(row.startDate).slice(3)])),
      date('payDate', 'Ngày trả lương')]} initial={{ payDate: vietnamDate() }} submit="Tính bảng lương"
      onSave={hrmApi.calculatePayroll} onClose={() => setEdit(null)} onDone={id => { setCurrent(id); setPage(1); setTab('periods'); reload(); }}>
      {attendance.error && <p className="error" role="alert">{attendance.error}</p>}
      {!attendance.loading && !attendance.error && !attendance.data?.some(row => row.status === 'Locked') && <p className="muted">Cần chốt một kỳ công trước khi tính lương.</p>}
    </Editor>}
    {edit?.type === 'transition' && <Editor drawer={false} title={actions[edit.row.status][1]} fields={[]} submit="Xác nhận"
      onSave={(_, signal) => hrmApi.payrollStatus(edit.row.id, { action: actions[edit.row.status][0], expectedRevision: edit.row.revision }, signal)}
      onClose={() => setEdit(null)} onDone={reload}>
      <p>Kỳ trả lương ngày {displayDate(edit.row.payDate)}. {edit.row.status === 'Calculated' ? 'Phiếu lương sẽ hiển thị trong cổng nhân viên sau khi duyệt.' : 'Kiểm tra kỳ trước khi cập nhật trạng thái.'}</p>
    </Editor>}
    {slip && <PayslipDialog slip={slip} onClose={() => setSlip(null)} />}
  </div>;
}

const estimateFields = [
  date('payDate', 'Ngày trả lương'), numeric('baseSalary', 'Lương hợp đồng (₫)'), numeric('insuranceSalary', 'Lương đóng bảo hiểm (₫)'),
  numeric('standardDays', 'Công chuẩn', .5, 31, '.5'), numeric('paidDays', 'Công hưởng lương', 0, 31, '.01'),
  numeric('unpaidDays', 'Ngày không hưởng lương', 0, 31, '.01'), numeric('region', 'Vùng lương tối thiểu', 1, 4),
  numeric('dependents', 'Số người phụ thuộc', 0, 50), select('taxMethod', 'Cách khấu trừ', optionsOf(vi.taxMethods)),
  numeric('overtimeHours', 'Giờ tăng ca', 0, 40, '.01'), numeric('overtimeMultiplier', 'Hệ số tăng ca', 1, 4, '.1'),
];

function PayEstimator() {
  const [values, setValues] = useState(() => ({ payDate: vietnamDate(), baseSalary: 28000000, insuranceSalary: 20000000,
    standardDays: 22, paidDays: 22, unpaidDays: 0, region: 1, dependents: 1, taxMethod: 'Progressive', overtimeHours: 8, overtimeMultiplier: 1.5 }));
  const [result, setResult] = useState(null);
  const action = useAction(setResult);

  return <div className="split-grid calculator">
    <Panel title="Thông số tính thử"><form className="panel-body" onSubmit={event => { event.preventDefault(); void action.run(signal => hrmApi.estimatePay(values, signal)); }}>
      <div className="form-grid">{estimateFields.map(field => <Field key={field.key} field={field} values={values}
        onChange={(key, value) => { setResult(null); setValues(prev => ({ ...prev, [key]: value })); }} />)}</div>
      {action.error && <p className="error" role="alert">{action.error}</p>}
      <div className="action-row"><button className="button primary" disabled={action.pending}><Calculator />Tính thử</button></div>
    </form></Panel>
    <Panel title="Kết quả ước tính"><div className="panel-body" aria-live="polite">
      {result ? <><div className="net-block"><span>Thực nhận</span><strong className="digits">{money(result.net)}</strong></div>
        <dl className="detail-grid amounts">{[['gross', 'Tổng thu nhập'], ['overtimePay', 'Tiền tăng ca'], ['overtimeExempt', 'Tăng ca miễn thuế'],
          ['insuranceBase', 'Căn cứ BHXH'], ['employeeSocial', 'BHXH nhân viên'], ['employeeHealth', 'BHYT nhân viên'],
          ['employeeUnemployment', 'BHTN nhân viên'], ['assessableIncome', 'Thu nhập tính thuế'], ['tax', 'Thuế TNCN'],
          ['employerInsurance', 'BH doanh nghiệp'], ['unionFee', 'Kinh phí công đoàn'], ['employerCost', 'Tổng chi phí doanh nghiệp']]
          .map(([key, label]) => <div className="detail-pair" key={key}><dt>{label}</dt><dd className="digits">{money(result[key])}</dd></div>)}</dl>
        {result.insuranceSuspended && <p className="warning">Tạm ngưng tính bảo hiểm do có từ 14 ngày công không hưởng lương theo cấu hình.</p>}</>
        : <p className="muted">Nhập thông số rồi chọn Tính thử để xem kết quả.</p>}
    </div></Panel>
  </div>;
}

export function PayslipTable({ rows, onOpen }) {
  return <DataTable title="Phiếu lương" rows={rows} columns={[
    { key: 'employeeName', label: 'Nhân viên', render: row => <button className="text-link" onClick={() => onOpen(row)}>{row.employeeName}</button> },
    { key: 'payDate', label: 'Ngày trả', render: row => displayDate(row.payDate) },
    ...annualMoney.map(([key, label]) => ({ key, label, render: row => <span className="digits">{money(row[key])}</span> })),
  ]} />;
}

export function PayslipDialog({ slip, onClose }) {
  return <DialogModal title="Phiếu lương" drawer onClose={onClose}>
    <article className="stack print-target">
      <header className="slip-header"><span>OnePortal HRM</span><h2>Phiếu lương</h2><p>Kỳ trả ngày {displayDate(slip.payDate)}</p></header>
      <dl className="detail-grid"><dt>Nhân viên</dt><dd>{slip.employeeName}</dd><dt>Mã nhân viên</dt><dd>{slip.employeeCode}</dd>
        <dt>Ngày công</dt><dd>{number(slip.paidDays)} / {number(slip.standardDays)}</dd></dl>
      <dl className="detail-grid amounts">{[['baseSalary', 'Lương hợp đồng'], ['overtimePay', 'Tiền tăng ca'], ['overtimeExempt', 'Tăng ca miễn thuế'], ['welfarePay', 'Phúc lợi gộp lương'],
        ...annualMoney].map(([key, label]) => <div className="detail-pair" key={key}><dt>{label}</dt><dd className="digits">{money(slip[key])}</dd></div>)}</dl>
    </article>
    <div className="action-row"><button className="button primary" onClick={() => window.print()}><Printer />In phiếu lương</button></div>
  </DialogModal>;
}

async function allPayslips(id, signal) {
  const result = [];
  for (let page = 1; page <= 10000; page++) {
    const items = await hrmApi.payslips(id, { page }, signal);
    result.push(...items);
    if (items.length < 50) return result;
  }
  throw new Error('Kỳ lương vượt giới hạn xuất tệp.');
}

function exportPayroll(rows, day) {
  const field = value => {
    const text = String(value ?? '');
    return '"' + (/^[\s]*[=+@-]/.test(text) ? "'" : '') + text.replaceAll('"', '""') + '"';
  };
  const heading = ['Mã NV', 'Nhân viên', 'Ngày trả lương', ...annualMoney.map(([, label]) => label)];
  const data = [heading.map(field).join(','), ...rows.map(row => [row.employeeCode, row.employeeName, row.payDate,
    ...annualMoney.map(([key]) => row[key])].map(field).join(','))].join('\r\n');
  const url = URL.createObjectURL(new Blob(['\ufeff', data], { type: 'text/csv;charset=utf-8' }));
  const link = document.createElement('a'); link.href = url; link.download = 'bang-luong-' + day + '.csv'; link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
