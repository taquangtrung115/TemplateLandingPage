import { Link, Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';
import { paths } from '../routes';
import { Resource } from './Primitives';

export default function WorkspaceGate({ admin = false }) {
  const auth = useAuth();
  const location = useLocation();
  if (!auth.token || auth.session.status === 401)
    return <Navigate to={paths.login} replace state={{ from: location.pathname + location.search }} />;
  if (auth.session.loading || auth.session.error) return <main className="entry"><Resource resource={auth.session} pending="Đang kiểm tra quyền truy cập…" />
    {auth.session.error && <button className="button" onClick={auth.logout}>Đổi tài khoản</button>}</main>;
  if (!auth.role || admin && auth.role !== 'Admin') return <main className="entry"><section className="panel entry-card">
    <h1>Quyền truy cập HRM</h1><p role="alert">Tài khoản cần {admin ? 'quyền quản trị' : 'quyền thành viên'} trong không gian này.</p>
    <div className="action-row">{auth.role && <Link to={paths.me} className="button">Cổng nhân viên</Link>}
      <button type="button" className="button primary" onClick={auth.logout}>Đổi tài khoản</button></div>
  </section></main>;
  return <Outlet />;
}
