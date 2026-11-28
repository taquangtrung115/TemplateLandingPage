import { useState } from 'react';
import { Plus } from 'lucide-react';
import { useSearchParams } from 'react-router-dom';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { displayDate, money, vietnamDate } from '../../utils/dates';
import { area, date, Editor, numeric, optionsFor, optionsOf, select, text } from '../../components/Fields';
import { Badge, Filter, Pager, Panel, Resource } from '../../components/Primitives';
import DataTable from '../../components/DataTable';
import DialogModal from '../../components/DialogModal';

export default function ContractsPage() {
  const [params, setParams] = useSearchParams();
  const employeeId = params.get('employeeId') || undefined;
  const expiringDays = params.get('expiring') || undefined;
  const [page, setPage] = useState(1);
  const [edit, setEdit] = useState(null);
  const [detail, setDetail] = useState(null);
  const resource = useResource(signal => hrmApi.contracts({ employeeId, expiringDays, page }, signal), [employeeId, expiringDays, page].join(':'));
  const employees = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'contract-employees', Boolean(edit));
  const fields = values => [
    select('employeeId', 'Nhân viên', optionsFor(employees.data?.filter(row => !row.isDemo), 'fullName')),
    text('contractNumber', 'Số hợp đồng', false, { maxLength: 80 }), select('contractType', 'Loại hợp đồng', optionsOf(vi.contractTypes)),
    date('signedDate', 'Ngày ký'), date('effectiveFrom', 'Hiệu lực từ'),
    ...(values.contractType === 'Indefinite' ? [] : [date('effectiveTo', 'Hiệu lực đến', values.contractType === 'Service')]),
    numeric('baseSalary', 'Lương hợp đồng (₫)'), numeric('insuranceSalary', 'Lương đóng bảo hiểm (₫)'),
    select('taxMethod', 'Phương pháp thuế', optionsOf(vi.taxMethods)),
    select('status', 'Trạng thái', ['Draft', 'Active', 'Terminated'].map(key => [key, vi.statuses[key]])), area('note', 'Ghi chú', true),
  ];
  return <div className="stack"><header className="page-head"><h1>Hợp đồng & Phụ lục</h1>
    <button className="button primary" onClick={() => setEdit({})}><Plus />Thêm hợp đồng</button></header>
    <Panel><div className="toolbar table-filters">
      <Filter label="Hợp đồng đến hạn" value={expiringDays} all="Tất cả hợp đồng" choices={ [['30', 'Hết hạn trong 30 ngày'], ['15', 'Hết hạn trong 15 ngày'], ['7', 'Hết hạn trong 7 ngày']] }
        onChange={value => { setPage(1); setParams(current => { const next = new URLSearchParams(current); if (value) next.set('expiring', value); else next.delete('expiring'); return next; }); }} />
      {employeeId && <button className="button" onClick={() => { setPage(1); setParams(current => { const next = new URLSearchParams(current); next.delete('employeeId'); return next; }); }}>Bỏ lọc nhân viên</button>}
    </div>
    <Resource resource={resource}>{rows => <><DataTable title="Hợp đồng lao động" rows={rows} columns={[
      { key: 'contractNumber', label: 'Số hợp đồng', render: row => <button className="text-link" onClick={() => setDetail(row)}>{row.contractNumber}</button> },
      { key: 'employeeName', label: 'Nhân viên' }, { key: 'contractType', label: 'Loại', render: row => vi.contractTypes[row.contractType] },
      { key: 'effectiveFrom', label: 'Từ ngày', render: row => displayDate(row.effectiveFrom) }, { key: 'effectiveTo', label: 'Đến ngày', render: row => displayDate(row.effectiveTo) },
      { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
      { key: 'actions', label: 'Thao tác', sort: false, render: row => row.status === 'Draft' ? <button className="button small" onClick={() => setEdit(row)}>Sửa</button> : <button className="button small" onClick={() => setDetail(row)}>Chi tiết</button> },
    ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource></Panel>
    {edit && <Editor title={edit.id ? 'Sửa hợp đồng' : 'Thêm hợp đồng'} fields={fields}
      initial={{ employeeId, signedDate: vietnamDate(), effectiveFrom: vietnamDate(), baseSalary: 0, insuranceSalary: 0, status: 'Draft', taxMethod: 'Progressive', ...edit }}
      onSave={(values, signal) => hrmApi.saveContract(edit.id, { ...values, effectiveTo: values.contractType === 'Indefinite' ? null : values.effectiveTo, expectedRevision: edit.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={resource.refresh} />}
    {detail && <ContractDetail row={detail} onClose={() => setDetail(null)} />}
  </div>;
}

function ContractDetail({ row, onClose }) {
  const addendums = useResource(signal => hrmApi.addendums(row.id, signal), row.id);
  const [edit, setEdit] = useState(false);
  return edit ? <Editor title="Thêm phụ lục lương" fields={[text('addendumNumber', 'Số phụ lục', false, { maxLength: 80 }), date('effectiveFrom', 'Hiệu lực từ'),
    numeric('baseSalary', 'Lương hợp đồng (₫)'), numeric('insuranceSalary', 'Lương đóng bảo hiểm (₫)'), area('summary', 'Nội dung thay đổi')]}
    initial={{ effectiveFrom: vietnamDate(), baseSalary: row.baseSalary, insuranceSalary: row.insuranceSalary }}
    onSave={(values, signal) => hrmApi.createAddendum(row.id, values, signal)} onClose={() => setEdit(false)} onDone={addendums.refresh} />
    : <DialogModal title={row.contractNumber} drawer onClose={onClose}>
      <section className="stack print-target"><h3>{row.employeeName}</h3><dl className="detail-grid">
        <dt>Loại hợp đồng</dt><dd>{vi.contractTypes[row.contractType]}</dd><dt>Ngày ký</dt><dd>{displayDate(row.signedDate)}</dd>
        <dt>Hiệu lực</dt><dd>{displayDate(row.effectiveFrom)} → {displayDate(row.effectiveTo)}</dd><dt>Lương hợp đồng</dt><dd>{money(row.baseSalary)}</dd>
        <dt>Lương đóng bảo hiểm</dt><dd>{money(row.insuranceSalary)}</dd><dt>Ghi chú</dt><dd>{row.note || '—'}</dd>
      </dl>
      <h3>Phụ lục lương</h3><Resource resource={addendums}>{rows => <DataTable title="Phụ lục lương" rows={rows} columns={[
        { key: 'addendumNumber', label: 'Số phụ lục' }, { key: 'effectiveFrom', label: 'Hiệu lực', render: item => displayDate(item.effectiveFrom) },
        { key: 'baseSalary', label: 'Lương', render: item => money(item.baseSalary) }, { key: 'summary', label: 'Nội dung' },
      ]} />}</Resource></section>
      <div className="action-row"><button className="button" onClick={() => window.print()}>In chi tiết</button>
        {row.status === 'Active' && !row.contractNumber.startsWith('DEMO-') && <button className="button primary" onClick={() => setEdit(true)}><Plus />Thêm phụ lục</button>}</div>
    </DialogModal>;
}
