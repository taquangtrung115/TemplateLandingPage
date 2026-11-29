import { useState } from 'react';
import { ArrowLeft, ArrowUpRight, Building2, CalendarDays, MapPin } from 'lucide-react';
import { Link, useParams, useSearchParams } from 'react-router-dom';
import { Brand } from '../components/Shell';
import { area, Editor, text } from '../components/Fields';
import { Filter, Resource } from '../components/Primitives';
import { useResource } from '../hooks/use-resource';
import { hrmApi } from '../api/hrm-api';
import { paths } from '../routes';
import { displayDate } from '../utils/dates';
import { useAuth } from '../contexts/AuthContext';

export default function CareersPage() {
  const { slug } = useParams();
  const { key } = useAuth();
  const [query] = useSearchParams();
  const demo = key === 'personal' && query.get('demo') === 'true';
  const demoQuery = demo ? '?demo=true' : '';
  const [location, setLocation] = useState('');
  const [apply, setApply] = useState(null);
  const [sent, setSent] = useState('');
  const jobs = useResource(signal => hrmApi.careers(slug, signal, demo), (slug || 'careers') + demoQuery, Boolean(key));

  return <main className="careers">
    <header className="careers-header"><Brand to={paths.careers} workspace={key} /><Link className="button" to={paths.login}>Đăng nhập HRM</Link></header>
    <section className="careers-intro"><span className="section-meta"><Building2 size={16} />{key || 'OnePortal'}</span>
      <h1>{demo ? 'Vị trí tuyển dụng mẫu' : 'Vị trí đang tuyển'}</h1>
      <p className="muted">{demo ? 'Các tin mẫu dùng để kiểm thử giao diện. Hồ sơ ứng tuyển chỉ mở cho tin đang tuyển.' : 'Xem mô tả công việc, địa điểm và hạn nộp hồ sơ.'}</p>
      {!slug && key === 'personal' && <Link className="text-link" to={paths.careers + (demo ? '' : '?demo=true')} onClick={() => setLocation('')}>
        {demo ? 'Xem vị trí đang tuyển' : 'Xem vị trí mẫu'}
      </Link>}
    </section>
    {!key && <p>Vui lòng mở trang tuyển dụng từ địa chỉ workspace.</p>}
    {sent && <p className="success-note" role="status">Đã nhận hồ sơ ứng tuyển cho vị trí {sent}.</p>}
    <Resource resource={jobs}>{rows => slug ? <section className="panel career-detail">
      <Link className="text-link" to={paths.careers + demoQuery}><ArrowLeft size={16} />Tất cả vị trí</Link>
      {rows.map(row => <article key={row.id} className="stack">
        <h2>{row.title}</h2><JobMeta row={row} />
        <div className="preformatted">{row.description}</div>
        {!demo && <button className="button primary" onClick={() => setApply(row)}>Nộp hồ sơ<ArrowUpRight /></button>}
      </article>)}
    </section> : <div className="stack">
      {!!rows.length && <div className="toolbar"><Filter label="Chi nhánh" value={location} all="Tất cả chi nhánh" choices={[...new Set(rows.map(row => row.branchName))].map(name => [name, name])} onChange={setLocation} /></div>}
      {!rows.length && <p className="panel panel-body muted">{demo ? 'Hiện chưa có vị trí mẫu.' : 'Hiện chưa có vị trí nhận hồ sơ.'}</p>}
      {rows.filter(row => !location || row.branchName === location).map(row => <Link className="panel job-card" key={row.id} to={paths.careers + '/' + row.slug + demoQuery}>
        <div><h2>{row.title}</h2><JobMeta row={row} /></div><ArrowUpRight /></Link>)}
    </div>}</Resource>
    {apply && !demo && <Editor drawer={false} title={'Ứng tuyển ' + apply.title} submit="Gửi hồ sơ" initial={{}}
      fields={[text('fullName', 'Họ và tên'), text('email', 'Email', false, { type: 'email', maxLength: 254 }),
        text('phone', 'Số điện thoại', false, { type: 'tel', maxLength: 40 }), text('resumeUrl', 'Liên kết CV', true, { type: 'url', maxLength: 1000, hint: 'Dùng một liên kết HTTPS có thể mở bởi bộ phận tuyển dụng.' }),
        area('coverLetter', 'Giới thiệu', true, 4000)]}
      onSave={(values, signal) => hrmApi.apply({ ...values, slug: apply.slug }, signal)} onClose={() => setApply(null)} onDone={() => setSent(apply.title)} />}
  </main>;
}

function JobMeta({ row }) {
  return <div className="job-meta"><span><Building2 size={14} />{row.departmentName}</span>
    <span><MapPin size={14} />{row.branchName}</span>{row.deadline && <span><CalendarDays size={14} />{displayDate(row.deadline)}</span>}</div>;
}
