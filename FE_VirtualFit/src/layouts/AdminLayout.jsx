import { Boxes, CreditCard, LayoutDashboard, LogOut, Package, ReceiptText, Shirt, Store } from 'lucide-react';
import { Link, NavLink, Outlet } from 'react-router-dom';
import { useAuth } from '../contexts/AuthContext';
import { paths } from '../routes/paths';

const nav = [
  [paths.admin, 'Tổng quan', LayoutDashboard], [paths.adminCatalog, 'Danh mục & SKU', Shirt], [paths.adminInventory, 'Tồn kho', Boxes],
  [paths.adminOrders, 'Đơn hàng', Package], [paths.adminBills, 'Hóa đơn', ReceiptText], [paths.adminPayments, 'Thanh toán', CreditCard],
];

export default function AdminLayout() {
  const { logout } = useAuth();
  return <div className="admin-layout">
    <aside className="admin-sidebar">
      <Link className="wordmark" to={paths.admin}>VirtualFit<span> Admin</span></Link>
      <nav aria-label="Quản trị VirtualFit">
        {nav.map(([path, name, Icon]) => <NavLink end to={path} key={path}><Icon size={18} />{name}</NavLink>)}
      </nav>
      <div className="admin-tools"><Link to={paths.home}><Store size={18} /> Studio</Link>
        <button onClick={logout}><LogOut size={18} /> Đăng xuất</button></div>
    </aside>
    <main className="admin-main"><Outlet /></main>
  </div>;
}
