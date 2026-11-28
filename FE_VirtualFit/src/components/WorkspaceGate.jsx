import { Link, Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';
import { paths } from '../routes/paths';

export default function WorkspaceGate() {
  const auth = useAuth();
  const location = useLocation();
  if (!auth.token) return <Navigate to={paths.login} replace state={{ from: location.pathname + location.search }} />;
  if (auth.loading) return <p className="page loading" role="status">Đang kiểm tra quyền quản trị</p>;
  if (auth.isAdmin) return <Outlet />;
  return <main className="page narrow"><section className="surface stack">
    <h1>Quản trị VirtualFit</h1><p role="alert">{auth.error || 'Tài khoản cần quyền Admin của workspace này.'}</p>
    <div className="button-row">
      {auth.error && <button className="button subtle" onClick={auth.retry}>Thử lại</button>}
      <button className="button subtle" onClick={auth.logout}>Đổi tài khoản</button>
      <Link className="button primary" to={paths.shop}>Về cửa hàng</Link>
    </div>
  </section></main>;
}
