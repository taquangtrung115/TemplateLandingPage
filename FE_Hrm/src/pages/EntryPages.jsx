import { useState } from 'react';
import { ArrowRight, Building2, LogIn } from 'lucide-react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { Brand } from '../components/Shell';
import { Field, text, useAction } from '../components/Fields';
import { useAuth } from '../contexts/AuthContext';
import { paths } from '../routes';
import { workspacePattern } from '../utils/tenantScope';

function WorkspacePicker() {
  const [key, setKey] = useState(import.meta.env.VITE_HRM_TENANT_KEY || '');
  return <main className="entry"><section className="panel entry-card">
    <Brand to="/" /><h1>Chọn không gian HRM</h1>
    <p className="muted">Nhập mã workspace hoặc mở HRM từ OnePortal.</p>
    <form className="stack" onSubmit={event => { event.preventDefault(); if (workspacePattern.test(key)) window.location.assign('/t/' + key + paths.login); }}>
      <Field field={text('workspace', 'Mã workspace', false, { pattern: '[a-z0-9][a-z0-9\\-]{1,62}', maxLength: 63, autoComplete: 'organization' })}
        values={{ workspace: key }} onChange={(_, value) => setKey(value)} />
      <button className="button primary"><Building2 />Mở workspace<ArrowRight /></button>
    </form>
  </section></main>;
}

export function LoginPage() {
  const auth = useAuth();
  const { state } = useLocation();
  const [values, setValues] = useState({});
  const action = useAction();
  if (!auth.key) return <WorkspacePicker />;

  if (auth.role === 'Admin' || auth.role === 'User') {
    const fallback = auth.role === 'Admin' ? paths.admin : paths.me;
    const wanted = typeof state?.from === 'string' && /^\/(?:admin|me)(?:\/|\?|$)/.test(state.from) ? state.from : fallback;
    return <Navigate replace to={auth.role !== 'Admin' && wanted.startsWith('/admin') ? fallback : wanted} />;
  }

  const fields = [text('email', 'Email OnePortal', false, { type: 'email', autoComplete: 'username', maxLength: 254 }),
    text('password', 'Mật khẩu', false, { type: 'password', autoComplete: 'current-password' })];
  return <main className="entry"><section className="panel entry-card">
    <Brand to="/" workspace={auth.key} /><h1>Đăng nhập HRM</h1>
    <p className="muted">Dùng tài khoản OnePortal được cấp cho workspace này.</p>
    <form className="stack" onSubmit={event => { event.preventDefault(); void action.run(signal => auth.login(values, signal)); }}>
      {fields.map(field => <Field key={field.key} field={field} values={values} onChange={(key, value) => setValues(prev => ({ ...prev, [key]: value }))} />)}
      {(action.error || auth.session.error) && <p className="error" role="alert">{action.error || auth.session.error}</p>}
      {auth.token && !auth.role && !auth.session.loading && !auth.session.error && <p className="error" role="alert">Tài khoản chưa được cấp quyền HRM.</p>}
      <button className="button primary" disabled={action.pending || auth.session.loading}><LogIn />{action.pending || auth.session.loading ? 'Đang kiểm tra…' : 'Đăng nhập'}</button>
    </form>
    <Link className="text-link" to={paths.careers}>Xem vị trí tuyển dụng<ArrowRight size={16} /></Link>
  </section></main>;
}
