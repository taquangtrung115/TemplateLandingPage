import { useState } from 'react';
import { ArrowLeft, Plus, Search } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { paths } from '../../routes';
import { displayDate, vietnamDate } from '../../utils/dates';
import DataTable from '../../components/DataTable';
import { Avatar, Badge, Pager, Panel, Resource } from '../../components/Primitives';
import { check, date, Editor, numeric, optionsFor, select, text } from '../../components/Fields';
import Tabs from '../../components/Tabs';

const employment = ['Active', 'Onboarding', 'Probation', 'OnLeave', 'Terminated'].map(key => [key, vi.statuses[key]]);
const active = items => (items || []).filter(row => row.isActive);

export function EmployeeEditor({ organization, employee, onClose, onDone }) {
  const org = organization.data;
  const managers = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'manager-options');
  const availableAccounts = (org?.members || []).filter(member => !member.employeeId || member.id === employee?.userId);
  if (employee?.userId && !availableAccounts.some(member => member.id === employee.userId))
    availableAccounts.unshift({ id: employee.userId, email: 'Tài khoản đang liên kết' });
  return <Editor title={employee ? 'Sửa hồ sơ nhân sự' : 'Thêm hồ sơ nhân sự'}
    fields={values => [text('employeeCode', 'Mã nhân viên', false, { maxLength: 80 }), text('fullName', 'Họ và tên'),
      text('workEmail', 'Email công việc', false, { type: 'email', maxLength: 254 }), text('phoneNumber', 'Số điện thoại', true, { maxLength: 40 }),
      select('branchId', 'Chi nhánh', optionsFor(active(org?.branches))), select('departmentId', 'Phòng ban', optionsFor(active(org?.departments).filter(row => !row.branchId || row.branchId === values.branchId))),
      select('positionId', 'Chức danh', optionsFor(active(org?.positions).filter(row => !row.departmentId || row.departmentId === values.departmentId))),
      select('userId', 'Tài khoản OnePortal', optionsFor(availableAccounts, 'email'), true),
      select('managerId', 'Quản lý trực tiếp', optionsFor(managers.data?.filter(row => !row.isDemo && row.id !== employee?.id && row.status !== 'Terminated'), 'fullName'), true),
      date('hireDate', 'Ngày vào làm'), date('dateOfBirth', 'Ngày sinh', true), select('status', 'Trạng thái', employment)]}
    initial={employee || { hireDate: vietnamDate(), status: 'Active', branchId: org?.branches?.[0]?.id }}
    onSave={(values, signal) => {
      if (!org) throw new Error(organization.error || 'Danh mục tổ chức đang tải. Hãy thử lại.');
      return hrmApi.saveEmployee(employee?.id, { ...values, expectedRevision: employee?.revision || 0 }, signal);
    }} onClose={onClose} onDone={onDone} />;
}

const kinds = [['branches', 'Chi nhánh'], ['departments', 'Phòng ban'], ['positions', 'Chức danh']];
export function EmployeesPage() {
  const [tab, setTab] = useState('employees');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [edit, setEdit] = useState(null);
  const org = useResource(hrmApi.organization, 'org');
  const employees = useResource(signal => hrmApi.employees({ search, page }, signal), 'employee-' + page + '-' + search, tab === 'employees');

  return <div className="stack"><header className="page-head"><div><h1>Hồ sơ & Tổ chức</h1></div><button onClick={() => setEdit({ kind: tab })} className="button primary"><Plus />
    {tab === 'employees' ? 'Thêm nhân sự' : 'Thêm ' + (kinds.find(([key]) => key === tab)?.[1] || '').toLocaleLowerCase('vi')}</button></header>
    <Tabs label="Tổ chức nhân sự" value={tab} onChange={setTab} options={ [['employees', 'Nhân sự'], ...kinds] }>
      {tab === 'employees' ? <Panel><div className="toolbar table-filters"><label className="search-input"><Search /><input aria-label="Tìm hồ sơ" placeholder="Tìm theo tên, mã hoặc email"
        maxLength={120} value={search} onChange={event => { setSearch(event.target.value); setPage(1); }} /></label></div>
        <Resource resource={employees}>{rows => <><DataTable title="Hồ sơ nhân sự" rows={rows} columns={[
          { key: 'fullName', label: 'Nhân viên', render: row => <Link className="cell-person" to={paths.employees + '/' + row.id}><Avatar name={row.fullName} tone={row.fullName.length} /><span><strong>{row.fullName}</strong><small>{row.workEmail}</small></span></Link> },
          { key: 'employeeCode', label: 'Mã NV' }, { key: 'departmentId', label: 'Phòng ban', sort: row => org.data?.departments.find(item => item.id === row.departmentId)?.name, render: row => org.data?.departments.find(item => item.id === row.departmentId)?.name || '—' },
          { key: 'hireDate', label: 'Ngày vào làm', render: row => displayDate(row.hireDate) }, { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
        ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource>
      </Panel> : <Resource resource={org}>{data => <Panel><DataTable title={kinds.find(([key]) => key === tab)?.[1]} rows={data[tab]} columns={[
        { key: 'code', label: 'Mã' }, { key: 'name', label: 'Tên' },
        ...(tab === 'departments' ? [{ key: 'parentDepartmentId', label: 'Phòng ban cấp trên', render: row => data.departments.find(entry => entry.id === row.parentDepartmentId)?.name || '—' }] : []),
        ...(tab === 'branches' ? [{ key: 'insuranceRegion', label: 'Vùng BH' }, { key: 'latitude', label: 'GPS', render: row => row.latitude == null ? 'Chưa cấu hình' : row.latitude + ', ' + row.longitude }] : []),
        { key: 'isActive', label: 'Trạng thái', render: row => row.isActive ? 'Hoạt động' : 'Tạm dừng' },
        { key: 'actions', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit({ kind: tab, row })}>Sửa</button> },
      ]} /></Panel>}</Resource>}
    </Tabs>
    {edit?.kind === 'employees' && <EmployeeEditor organization={org} onClose={() => setEdit(null)} onDone={() => { employees.refresh(); org.refresh(); }} />}
    {edit && edit.kind !== 'employees' && <OrganizationEditor data={org.data} edit={edit} onClose={() => setEdit(null)} onDone={org.refresh} />}
  </div>;
}

function OrganizationEditor({ edit, data, onClose, onDone }) {
  const { kind, row } = edit;
  const fields = [text('code', 'Mã', false, { maxLength: 80 }), text('name', 'Tên')];
  if (kind === 'branches') fields.push(text('address', 'Địa chỉ', true), numeric('insuranceRegion', 'Vùng bảo hiểm', 1, 4),
    numeric('latitude', 'Vĩ độ GPS', -90, 90, 'any', true), numeric('longitude', 'Kinh độ GPS', -180, 180, 'any', true),
    numeric('geofenceRadiusMeters', 'Bán kính (m)', 25, 2000));
  if (kind === 'departments') fields.push(select('branchId', 'Chi nhánh', optionsFor(active(data?.branches)), true),
    select('parentDepartmentId', 'Phòng ban cấp trên', optionsFor(active(data?.departments).filter(entry => entry.id !== row?.id)), true));
  if (kind === 'positions') fields.push(select('departmentId', 'Phòng ban', optionsFor(active(data?.departments)), true));
  fields.push(check('isActive', 'Đang hoạt động'));

  return <Editor title={row ? 'Sửa danh mục tổ chức' : 'Thêm danh mục tổ chức'} fields={fields}
    initial={row || { isActive: true, insuranceRegion: 1, geofenceRadiusMeters: 150 }}
    onSave={(values, signal) => hrmApi.saveOrganization(kind, row?.id, { ...values, expectedRevision: row?.revision || 0 }, signal)}
    onClose={onClose} onDone={onDone} />;
}

export function EmployeeDetailPage() {
  const { id } = useParams();
  const employee = useResource(signal => hrmApi.employee(id, signal), id);
  const org = useResource(hrmApi.organization, 'employee-org');
  const dependents = useResource(signal => hrmApi.dependents(id, signal), id);
  const [edit, setEdit] = useState('');
  const social = [['Child', 'Con'], ['Spouse', 'Vợ / Chồng'], ['Parent', 'Cha / Mẹ'], ['Other', 'Khác']];
  return <Resource resource={employee}>{row => <div className="stack">
    <Link className="text-link" to={paths.employees}><ArrowLeft size={16} />Danh sách nhân sự</Link>
    <header className="page-head"><div className="cell-person"><Avatar name={row.fullName} tone={row.fullName.length} /><div><h1>{row.fullName}</h1><span className="muted">{row.employeeCode}{row.isDemo ? ' · Hồ sơ minh họa' : ''}</span></div></div>
      {!row.isDemo && <button className="button primary" onClick={() => setEdit('employee')}>Sửa hồ sơ</button>}</header>
    <div className="split-grid"><Panel title="Thông tin nhân sự"><dl className="detail-grid">
      <dt>Email</dt><dd>{row.workEmail}</dd><dt>Điện thoại</dt><dd>{row.phoneNumber || '—'}</dd><dt>Chi nhánh</dt><dd>{org.data?.branches.find(item => item.id === row.branchId)?.name || '—'}</dd>
      <dt>Phòng ban</dt><dd>{org.data?.departments.find(item => item.id === row.departmentId)?.name || '—'}</dd><dt>Ngày sinh</dt><dd>{displayDate(row.dateOfBirth)}</dd>
      <dt>Ngày vào làm</dt><dd>{displayDate(row.hireDate)}</dd><dt>Trạng thái</dt><dd><Badge value={row.status} /></dd>
    </dl></Panel><Panel title="Nghiệp vụ liên quan"><div className="stack panel-body">
      <Link className="text-link" to={paths.contracts + '?employeeId=' + row.id}>Hợp đồng & phụ lục</Link>
      <Link className="text-link" to={paths.attendance}>Bảng công</Link><Link className="text-link" to={paths.insurance}>Bảo hiểm</Link>
    </div></Panel></div>
    <Panel title="Người phụ thuộc" action={!row.isDemo && <button className="button small" onClick={() => setEdit('dependent')}><Plus />Thêm</button>}>
      <Resource resource={dependents}>{items => <DataTable title="Người phụ thuộc" rows={items} columns={[
        { key: 'fullName', label: 'Họ và tên' }, { key: 'relationship', label: 'Quan hệ', render: item => social.find(([key]) => key === item.relationship)?.[1] },
        { key: 'effectiveFrom', label: 'Có hiệu lực từ', render: item => displayDate(item.effectiveFrom) }, { key: 'effectiveTo', label: 'Đến', render: item => displayDate(item.effectiveTo) },
        { key: 'isApprovedForTax', label: 'Giảm trừ', render: item => item.isApprovedForTax ? 'Đã xác nhận' : 'Chưa xác nhận' },
      ]} />}</Resource>
    </Panel>
    {edit === 'employee' && <EmployeeEditor employee={row} organization={org} onClose={() => setEdit('')} onDone={employee.refresh} />}
    {edit === 'dependent' && <Editor title="Thêm người phụ thuộc" fields={[text('fullName', 'Họ và tên'), select('relationship', 'Quan hệ', social),
      date('effectiveFrom', 'Hiệu lực từ'), date('effectiveTo', 'Hiệu lực đến', true), check('isApprovedForTax', 'Đã xác nhận giảm trừ gia cảnh')]}
      initial={{ effectiveFrom: vietnamDate() }} onSave={(values, signal) => hrmApi.addDependent(id, values, signal)} onClose={() => setEdit('')} onDone={dependents.refresh} />}
  </div>}</Resource>;
}
