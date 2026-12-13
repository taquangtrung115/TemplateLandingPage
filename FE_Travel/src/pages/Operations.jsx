import { useCallback, useEffect, useState } from 'react';
import { Link, NavLink, useParams } from 'react-router-dom';
import { ArrowUpRight, CalendarDays, CircleHelp, ClipboardList, Compass, CreditCard, ListChecks, Map, Settings2, UsersRound } from 'lucide-react';
import { travelApi } from '../api/travel-api.js';
import { useResource } from '../hooks/use-resource.js';
import { adminPath, paths } from '../routes/paths.js';
import { readSession, staffSessionExpired, workspaceKey, writeSession } from '../utils/workspace.js';
import AdminCatalog from '../components/operations/AdminCatalog.jsx';
import AdminQueue from '../components/operations/AdminQueue.jsx';
import AdminSchedule from '../components/operations/AdminSchedule.jsx';
import AdminSettings from '../components/operations/AdminSettings.jsx';
import AdminDeparturesBoard from '../components/operations/AdminDeparturesBoard.jsx';

const sections = [
  ['tours', 'Tour', Map], ['departures', 'Chuyến khởi hành', CalendarDays], ['dispatch', 'Chuẩn bị khởi hành', ClipboardList], ['guides', 'Hướng dẫn viên', UsersRound],
  ['schedule', 'Lịch hướng dẫn viên', CalendarDays], ['bookings', 'Booking', ListChecks], ['payments', 'Thanh toán', CreditCard],
  ['tickets', 'Yêu cầu hỗ trợ', CircleHelp], ['settings', 'Cài đặt', Settings2],
];

export default function Operations() {
  const { section = 'tours' } = useParams();
  const [token, setToken] = useState(() => readSession('staff'));
  const [version, setVersion] = useState(0);
  const getContext = useCallback(signal => travelApi.context(signal), []);
  const access = useResource(getContext, token ? 'context:' + version : null);
  const selected = sections.find(([id]) => id === section);
  const isAdmin = access.data?.role === 'Admin' && access.data?.appKey === 'travel';

  useEffect(() => {
    const refresh = () => setToken(readSession('staff'));
    window.addEventListener(staffSessionExpired, refresh);
    return () => window.removeEventListener(staffSessionExpired, refresh);
  }, []);

  function handleLogout() {
    writeSession('staff', '', '');
    setToken('');
    setVersion(value => value + 1);
  }

  if (!token) return <StaffLogin onLogin={value => {
    writeSession('staff', '', value);
    setToken(value);
    setVersion(current => current + 1);
  }} />;
  if (!isAdmin) return <section className="shell standard-page form-stack">
    <h1>Điều hành Travel</h1>
    {access.loading ? <p role="status">Đang kiểm tra quyền workspace…</p> : <>
      <p className="notice" role="alert">{access.error || 'Tài khoản thiếu quyền quản trị Travel của workspace này.'}</p>
      <div className="inline-actions"><button className="subtle" onClick={handleLogout}>Đổi tài khoản</button>
        {access.status !== 401 && <button className="subtle" onClick={() => setVersion(value => value + 1)}>Thử lại</button>}</div>
    </>}
  </section>;

  return <div className="ops-layout">
    <aside className="ops-sidebar">
      <Link to={paths.admin} className="brand"><Compass size={23} aria-hidden="true" /> Travel</Link>
      <p>{access.data.tenantName || workspaceKey()}</p>
      <nav aria-label="Điều hành Travel">{sections.map(([id, title, Icon]) => <NavLink to={adminPath(id)} key={id}
        className={() => section === id ? 'selected' : ''}><Icon size={17} aria-hidden="true" />{title}</NavLink>)}</nav>
      <Link className="ops-public" target="_blank" rel="noopener noreferrer" to={paths.home}>Mở trang bán tour <ArrowUpRight size={16} aria-hidden="true" /></Link>
      <button className="subtle" onClick={handleLogout}>Đăng xuất</button>
    </aside>
    <section className="ops-main" key={section}>
      <div className="ops-heading"><div><p className="eyebrow">Điều hành Travel</p><h1>{selected?.[1] || 'Không tìm thấy trang'}</h1></div></div>
      {['tours', 'guides', 'departures'].includes(section) && <AdminCatalog section={section} />}
      {['bookings', 'payments', 'tickets'].includes(section) && <AdminQueue key={section} section={section} />}
      {section === 'schedule' && <AdminSchedule />}
      {section === 'dispatch' && <AdminDeparturesBoard />}
      {section === 'settings' && <AdminSettings />}
    </section>
  </div>;
}

function StaffLogin({ onLogin }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function handleLogin(event) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      const result = await travelApi.login(Object.fromEntries(new FormData(event.currentTarget)));
      if (!result.token) throw new Error('Máy chủ chưa trả phiên đăng nhập.');
      onLogin(result.token);
    } catch (failure) { setError(failure.message); }
    finally { setBusy(false); }
  }
  return <section className="shell standard-page">
    <Link className="brand" to={paths.home}><Compass size={24} aria-hidden="true" /> Krung Travel</Link>
    <h1>Điều hành Travel</h1>
    <form className="surface narrow form-stack" onSubmit={handleLogin}>
      <label>Email OnePortal<input name="email" type="email" autoComplete="username" required /></label>
      <label>Mật khẩu<input name="password" type="password" autoComplete="current-password" required /></label>
      {error && <p className="notice" role="alert">{error}</p>}
      <button className="action" disabled={busy}>Đăng nhập</button>
    </form>
  </section>;
}
