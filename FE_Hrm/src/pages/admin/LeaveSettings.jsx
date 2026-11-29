import { useEffect, useState } from 'react';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import EmployeeTagPicker from '../../components/EmployeeTagPicker';
import { useAction } from '../../components/Fields';
import { Panel, Resource } from '../../components/Primitives';

const stageTypes = [['Manager', 'Quản lý trực tiếp'], ['HR', 'Vai trò HR'], ['Employee', 'Nhân viên được chỉ định']];

function PolicyForm({ policy, employees, onSaved }) {
  const [form, setForm] = useState(policy);
  const [kind, setKind] = useState('Leave');
  const [saved, setSaved] = useState(false);
  const action = useAction(() => { setSaved(true); onSaved(); });
  useEffect(() => { setForm(policy); }, [policy]);
  const stages = form.approvalFlows?.find(flow => flow.kind === kind)?.stages ?? [];
  const update = (key, value) => { setSaved(false); setForm(current => ({ ...current, [key]: value })); };
  function setStages(next) {
    update('approvalFlows', [...(form.approvalFlows ?? []).filter(flow => flow.kind !== kind), { kind, stages: next }]);
  }
  function editStage(index, next) {
    setStages(stages.map((row, i) => i === index ? { ...row, ...next } : row));
  }
  function reorder(index, offset) {
    const next = [...stages];
    [next[index], next[index + offset]] = [next[index + offset], next[index]];
    setStages(next);
  }

  return <form className="panel-body stack" onSubmit={event => {
    event.preventDefault();
    setSaved(false);
    void action.run(signal => hrmApi.saveLeavePolicy({ ...form, expectedRevision: policy.revision }, signal));
  }}>
    <fieldset disabled={action.pending} className="form-grid">
      <legend>Quỹ phép và đăng ký hộ</legend>
      {[['resetMonth', 'Tháng reset', 1, 12, 1], ['resetDay', 'Ngày reset', 1, 28, 1],
        ['annualDays', 'Ngày phép năm mặc định', 0, 366, .5], ['carryoverLimit', 'Tối đa số ngày phép năm chuyển sang kỳ sau', 0, 366, .5]]
        .map(([field, label, min, max, step]) => <label className="field" key={field}>{label}
          <input type="number" required min={min} max={max} step={step} value={form[field]} onChange={event => update(field, event.target.value === '' ? '' : Number(event.target.value))} />
        </label>)}
      <label className="check-field"><input type="checkbox" checked={form.allowProxyRequests}
        onChange={event => update('allowProxyRequests', event.target.checked)} />Cho phép HR đăng ký hộ</label>
      <p className="muted">Kỳ quỹ hiện tại {policy.currentLeaveYear}. Giá trị 0 tắt chuyển phép. Cấu hình áp dụng cho quỹ chưa được khởi tạo.</p>
    </fieldset>
    <fieldset disabled={action.pending} className="stack">
      <legend>Quy trình duyệt theo loại đơn</legend>
      <label className="field">Loại đơn
        <select value={kind} onChange={event => setKind(event.target.value)}>
          {Object.entries(vi.requestKinds).map(([key, label]) => <option key={key} value={key}>{label}</option>)}
        </select>
      </label>
      {stages.map((stage, index) => <section className="panel-body stack" key={index} aria-label={'Cấp duyệt ' + (index + 1)}>
        <div className="form-grid">
          <label className="field">Tên cấp {index + 1}
            <input value={stage.name} required maxLength={100} onChange={event => editStage(index, { name: event.target.value })} />
          </label>
          <label className="field">Người duyệt
            <select value={stage.approver} onChange={event => editStage(index, { approver: event.target.value, employeeId: null })}>
              {stageTypes.map(([key, label]) => <option key={key} value={key}>{label}</option>)}
            </select>
          </label>
          <label className="field">Hạn xử lý (giờ)
            <input type="number" min={1} max={720} step={1} value={stage.dueHours ?? ''} placeholder="Không đặt hạn"
              onChange={event => editStage(index, { dueHours: event.target.value === '' ? null : Number(event.target.value) })} />
          </label>
          {stage.approver === 'Employee' && <EmployeeTagPicker label={'Người duyệt cấp ' + (index + 1)}
            employees={employees} value={stage.employeeId} required onChange={value => editStage(index, { employeeId: value })} />}
        </div>
        <div className="toolbar">
          <button type="button" className="button small" disabled={index === 0} onClick={() => reorder(index, -1)}>Lên</button>
          <button type="button" className="button small" disabled={index === stages.length - 1} onClick={() => reorder(index, 1)}>Xuống</button>
          <button type="button" className="button small" onClick={() => setStages(stages.filter((_, i) => i !== index))}>Xóa cấp</button>
        </div>
      </section>)}
      <button type="button" className="button" disabled={stages.length >= 12}
        onClick={() => setStages([...stages, { name: '', approver: 'HR', employeeId: null }])}>Thêm cấp duyệt</button>
      <p className="muted">Hạn tính theo giờ kể từ khi cấp bắt đầu. HR xử lý cuối sau các cấp trên. Đơn đã gửi giữ nguyên cấu hình lúc nộp.</p>
    </fieldset>
    {action.error && <p className="error" role="alert">{action.error}</p>}
    {saved && <p role="status">Đã lưu chính sách HRM.</p>}
    <div className="action-row"><button className="button primary" disabled={action.pending}>{action.pending ? 'Đang lưu…' : 'Lưu chính sách'}</button></div>
  </form>;
}

export default function LeaveSettings() {
  const policy = useResource(hrmApi.leavePolicy, 'hr-leave-policy');
  const employees = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'hr-approval-employees');
  return <Panel title="Chính sách phép và quy trình duyệt">
    <Resource resource={policy}>{data => <PolicyForm policy={data} onSaved={policy.refresh}
      employees={employees.data?.filter(row => row.userId && row.status !== 'Terminated') ?? []} />}</Resource>
  </Panel>;
}
