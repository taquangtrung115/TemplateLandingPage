import { useState } from 'react';
import { ExternalLink, Plus } from 'lucide-react';
import { Link, useSearchParams } from 'react-router-dom';
import DataTable from '../../components/DataTable';
import Tabs from '../../components/Tabs';
import { area, check, date, Editor, employeePicker, numeric, optionsFor, select, text } from '../../components/Fields';
import { Badge, Filter, Pager, Panel, Resource } from '../../components/Primitives';
import { hrmApi } from '../../api/hrm-api';
import { useResource } from '../../hooks/use-resource';
import { vi } from '../../i18n/vi';
import { paths } from '../../routes';
import { displayDate, localClock, toLocalTime, vietnamDate } from '../../utils/dates';
import { criteriaText, parseCriteria, readScores, scoreFields, scoreValues } from '../../utils/appraisal-scorecard';

const stages = ['Applied', 'Screening', 'Interview', 'Offer', 'Hired', 'Rejected'];
const jobStatuses = ['Draft', 'Published', 'Paused', 'Closed'];
const statusOptions = keys => keys.map(key => [key, vi.statuses[key]]);

export function RecruitmentPage() {
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') === 'pipeline' ? 'pipeline' : 'jobs';
  const [page, setPage] = useState(1);
  const [jobId, setJob] = useState('');
  const [edit, setEdit] = useState(null);
  const org = useResource(hrmApi.organization, 'recruitment-org');
  const jobs = useResource(signal => hrmApi.jobs({ page: tab === 'jobs' ? page : 1 }, signal), 'jobs-' + tab + page);
  const candidates = useResource(signal => hrmApi.candidates({ jobId: jobId || undefined, page }, signal), jobId + page, tab === 'pipeline');

  return <div className="stack"><header className="page-head"><h1>Tuyển dụng</h1><div className="toolbar">
    <Link to={paths.careers} className="button"><ExternalLink />Trang tuyển dụng</Link>
    <button className="button primary" onClick={() => setEdit({ type: 'job' })}><Plus />Thêm vị trí</button>
  </div></header>
  <Tabs label="Quản lý tuyển dụng" value={tab} onChange={next => { setPage(1); setParams(next === 'pipeline' ? { tab: next } : {}); }}
    options={ [['jobs', 'Tin tuyển dụng'], ['pipeline', 'Hồ sơ ứng viên']] }>
    {tab === 'jobs' ? <Panel><Resource resource={jobs}>{rows => <><DataTable title="Tin tuyển dụng" rows={rows} columns={[
      { key: 'title', label: 'Vị trí' }, { key: 'departmentName', label: 'Phòng ban' }, { key: 'branchName', label: 'Chi nhánh' },
      { key: 'deadline', label: 'Hạn nhận hồ sơ', render: row => displayDate(row.deadline) }, { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
      { key: 'action', label: 'Thao tác', sort: false, render: row => <button className="button small" onClick={() => setEdit({ type: 'job', row })}>Sửa tin</button> },
    ]} /><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource></Panel> :
    <div className="stack"><div className="toolbar"><Filter label="Vị trí" value={jobId} all="Tất cả vị trí" choices={optionsFor(jobs.data, 'title')}
      onChange={value => { setJob(value); setPage(1); }} /></div>
      <Resource resource={candidates}>{rows => <><div className="pipeline" role="region" aria-label="Giai đoạn tuyển dụng" tabIndex={0}>{stages.map(stage => {
        const entries = rows.filter(row => row.stage === stage);
        return <section className="pipeline-column" key={stage}><h2>{vi.statuses[stage]} <span>{entries.length}</span></h2>
          {entries.map(row => <button className="candidate" key={row.id} onClick={() => setEdit({ type: stage === 'Offer' ? 'hire' : 'stage', row })}>
            <strong>{row.fullName}</strong><small>{row.jobTitle}</small>{row.interviewAtUtc && <small>{localClock(row.interviewAtUtc)} · {displayDate(vietnamDate(new Date(row.interviewAtUtc)))}</small>}
          </button>)}{!entries.length && <p className="muted">Chưa có hồ sơ</p>}</section>;
      })}</div><Pager page={page} count={rows.length} onChange={setPage} /></>}</Resource></div>}
  </Tabs>
  {edit?.type === 'job' && <Editor title={edit.row ? 'Sửa tin tuyển dụng' : 'Thêm tin tuyển dụng'} initial={edit.row || { status: 'Draft' }}
    fields={[text('title', 'Tên vị trí'), text('slug', 'Đường dẫn', false, { maxLength: 80, pattern: '[a-z0-9]+(?:\\-[a-z0-9]+)*', hint: 'Ví dụ: chuyen-vien-nhan-su' }),
      select('departmentId', 'Phòng ban', optionsFor(org.data?.departments.filter(row => row.isActive))),
      select('branchId', 'Chi nhánh', optionsFor(org.data?.branches.filter(row => row.isActive))), date('deadline', 'Hạn nhận hồ sơ', true),
      select('status', 'Trạng thái', statusOptions(jobStatuses)), area('description', 'Mô tả công việc', false, 4000)]}
    onSave={(values, signal) => hrmApi.saveJob(edit.row?.id, { ...values, expectedRevision: edit.row?.revision || 0 }, signal)}
    onClose={() => setEdit(null)} onDone={jobs.refresh} />}
  {edit && edit.type !== 'job' && <CandidateEditor mode={edit.type} row={edit.row} positions={org.data?.positions} onClose={() => setEdit(null)} onDone={candidates.refresh} />}
  </div>;
}

function CandidateEditor({ mode, row, positions, onClose, onDone }) {
  const next = { Applied: ['Screening'], Screening: ['Interview'], Interview: ['Interview', 'Offer'], Offer: [] }[row.stage];
  const [hire, setHire] = useState(mode === 'hire');
  const fields = hire ? [text('employeeCode', 'Mã nhân viên', false, { maxLength: 70 }), select('positionId', 'Chức danh', optionsFor(positions?.filter(item => item.isActive))),
    date('hireDate', 'Ngày bắt đầu'), date('probationEndDate', 'Ngày kết thúc thử việc'), numeric('probationSalary', 'Lương thử việc (₫)', 1)]
    : values => next ? [select('stage', 'Giai đoạn', statusOptions([...next, 'Rejected'])),
      ...(values.stage === 'Interview' ? [text('interviewAt', 'Giờ phỏng vấn (Việt Nam)', false, { type: 'datetime-local' })] : [])] : [];
  return <Editor key={String(hire)} title={row.fullName} fields={fields} initial={hire ? { hireDate: vietnamDate() } : { stage: next?.[0] || 'Rejected' }}
    submit={hire ? 'Tạo hồ sơ thử việc' : next ? 'Cập nhật' : 'Đóng'} onClose={onClose} onDone={onDone} onSave={(values, signal) =>
      hire ? hrmApi.hire(row.id, { ...values, expectedRevision: row.revision }, signal)
        : next ? hrmApi.stage(row.id, { stage: values.stage, interviewAt: values.interviewAt ? toLocalTime(values.interviewAt) : null, expectedRevision: row.revision }, signal) : Promise.resolve()}>
    <dl className="detail-grid compact"><dt>Email</dt><dd>{row.email}</dd><dt>Điện thoại</dt><dd>{row.phone}</dd>
      <dt>CV</dt><dd>{row.resumeUrl ? <a className="text-link" href={row.resumeUrl} target="_blank" rel="noreferrer">Mở liên kết CV</a> : '—'}</dd>
      <dt>Ghi chú</dt><dd>{row.coverLetter || '—'}</dd></dl>
    {row.stage === 'Offer' && <button type="button" className="text-link" onClick={() => setHire(!hire)}>{hire ? 'Xem lựa chọn từ chối' : 'Chuyển thành nhân viên'}</button>}
  </Editor>;
}

export function AppraisalsPage() {
  const [cycleId, setCycle] = useState('');
  const [edit, setEdit] = useState(null);
  const cycles = useResource(hrmApi.cycles, 'cycles');
  const selected = cycles.data?.find(row => row.id === cycleId) || cycles.data?.[0];
  const reviews = useResource(signal => hrmApi.reviews(false, { cycleId: selected.id }, signal), selected?.id, Boolean(selected));
  const employees = useResource(signal => hrmApi.employees({ pageSize: 100 }, signal), 'review-employees', edit?.kind === 'review');
  return <div className="stack"><header className="page-head"><h1>Đánh giá nhân sự</h1><button className="button primary" onClick={() => setEdit({ kind: 'cycle' })}><Plus />Tạo kỳ đánh giá</button></header>
    <Panel title="Kỳ đánh giá"><Resource resource={cycles}>{rows => <DataTable title="Kỳ đánh giá" rows={rows} columns={[
      { key: 'name', label: 'Kỳ', render: row => <button className="text-link" onClick={() => setCycle(row.id)}>{row.name}</button> },
      { key: 'startDate', label: 'Từ ngày', render: row => displayDate(row.startDate) }, { key: 'endDate', label: 'Đến ngày', render: row => displayDate(row.endDate) },
      { key: 'dueDate', label: 'Hạn nộp', render: row => displayDate(row.dueDate) },
      { key: 'criteria', label: 'Tiêu chí', sort: row => row.criteria.length, render: row => row.criteria.length || '—' },
      { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
      { key: 'action', label: 'Thao tác', sort: false, render: row => row.status !== 'Closed' && <button className="button small" onClick={() => setEdit({ kind: 'cycle', row })}>Sửa kỳ</button> },
    ]} />}</Resource></Panel>
    {selected && <Panel title={'Phiếu đánh giá · ' + selected.name} action={selected.status === 'Open' && <button className="button small" onClick={() => setEdit({ kind: 'review' })}><Plus />Thêm phiếu</button>}>
      <Resource resource={reviews}>{rows => <DataTable title="Phiếu đánh giá" rows={rows} columns={[
        { key: 'employeeName', label: 'Nhân viên' }, { key: 'selfScore', label: 'Tự đánh giá' }, { key: 'managerScore', label: 'Điểm của HR' },
        { key: 'status', label: 'Trạng thái', render: row => <Badge value={row.status} /> },
        { key: 'action', label: 'Thao tác', sort: false, render: row => row.status !== 'Finalized' && selected.status === 'Open' && <button className="button small" onClick={() => setEdit({ kind: 'review', row })}>Chấm điểm</button> },
      ]} />}</Resource>
    </Panel>}
    {edit?.kind === 'cycle' && <Editor title="Kỳ đánh giá" fields={[text('name', 'Tên kỳ'), date('startDate', 'Từ ngày'), date('endDate', 'Đến ngày'),
      date('dueDate', 'Hạn nộp'), select('status', 'Trạng thái', statusOptions(['Draft', 'Open', 'Closed'])),
      { ...area('criteriaText', 'Tiêu chí & trọng số', true, 6000), rows: 6,
        hint: 'Mỗi dòng: Mã | Tiêu chí | Trọng số % | Điểm tối đa. Ví dụ: KPI | Hoàn thành mục tiêu | 60 | 10' }]}
      initial={{ startDate: vietnamDate(), status: 'Draft', ...edit.row, criteriaText: criteriaText(edit.row?.criteria || cycles.data?.[0]?.criteria) }}
      onSave={(values, signal) => hrmApi.saveCycle(edit.row?.id, { ...values, criteria: parseCriteria(values.criteriaText), expectedRevision: edit.row?.revision || 0 }, signal)}
      onClose={() => setEdit(null)} onDone={cycles.refresh} />}
    {edit?.kind === 'review' && <Editor title={edit.row ? 'Chấm điểm ' + edit.row.employeeName : 'Thêm phiếu đánh giá'} fields={edit.row
      ? [...scoreFields(selected.criteria, 'Điểm của HR', true), area('feedback', 'Nhận xét của HR', true), check('finalize', 'Hoàn tất và công bố kết quả')]
      : [employeePicker('employeeId', 'Nhân viên', employees.data?.filter(row => !row.isDemo))]}
      initial={{ cycleId: selected.id, employeeId: edit.row?.employeeId, score: edit.row?.managerScore, feedback: edit.row?.feedback, ...scoreValues(edit.row?.managerBreakdown) }}
      onSave={(values, signal) => hrmApi.saveReview(edit.row?.id, { ...values, scores: edit.row ? readScores(selected.criteria, values) : [],
        expectedRevision: edit.row?.revision || 0 }, signal)} onClose={() => setEdit(null)} onDone={reviews.refresh}>
      {edit.row?.selfScore != null && <p className="success-note">Điểm tự đánh giá {edit.row.selfScore} / 100</p>}
    </Editor>}
  </div>;
}
