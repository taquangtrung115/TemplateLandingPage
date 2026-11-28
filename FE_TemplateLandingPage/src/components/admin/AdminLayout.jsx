import React from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { LayoutDashboard, Layers, Users, Home, LogOut, ShieldCheck, FolderTree, Compass, FileText } from 'lucide-react';
import useAuth from '../../hooks/useAuth';

export const AdminLayout = () => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const navItems = [
    { to: '/admin', end: true, label: 'Bảng Thống Kê', icon: LayoutDashboard },
    { to: '/admin/templates', end: false, label: 'Quản Lý Mẫu (Master)', icon: Layers },
    { to: '/admin/categories', end: false, label: 'Quản Lý Danh Mục', icon: FolderTree },
    { to: '/admin/menus', end: false, label: 'Quản Lý Menu Động', icon: Compass },
    { to: '/admin/users', end: false, label: 'Quản Lý Người Dùng', icon: Users },
    { to: '/admin/sites', end: false, label: 'Trang vô chủ', icon: FileText },
  ];

  return (
    <div className="min-h-screen flex bg-gray-50">
      {/* Admin Sidebar */}
      <aside className="sticky top-0 h-dvh self-start overflow-y-auto w-64 shrink-0 bg-gray-900 text-gray-300 flex-col justify-between hidden md:flex">
        <div>
          {/* Brand header */}
          <div className="h-16 px-6 border-b border-gray-800 flex items-center gap-3">
            <div className="w-8 h-8 rounded-lg bg-rose-600 flex items-center justify-center text-white font-bold">
              M
            </div>
            <div>
              <span className="font-bold text-white text-sm tracking-wide block">MotionAdmin</span>
              <span className="text-[10px] text-gray-500 uppercase tracking-widest flex items-center gap-1">
                <ShieldCheck className="w-3 h-3 text-emerald-500" /> Quản Trị Hệ Thống
              </span>
            </div>
          </div>

          {/* Navigation links */}
          <nav className="p-4 space-y-1">
            {navItems.map((item) => {
              const Icon = item.icon;
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  className={({ isActive }) =>
                    `flex items-center gap-3 px-4 py-3 rounded-2xl text-xs font-semibold transition-colors ${
                      isActive
                        ? 'bg-rose-600 text-white shadow-lg'
                        : 'text-gray-400 hover:text-white hover:bg-gray-800'
                    }`
                  }
                >
                  <Icon className="w-4 h-4" />
                  <span>{item.label}</span>
                </NavLink>
              );
            })}
          </nav>
        </div>

        {/* Sidebar Footer */}
        <div className="p-4 border-t border-gray-800 space-y-2">
          <NavLink
            to="/"
            className="flex items-center gap-2.5 px-4 py-2.5 rounded-xl text-xs text-gray-400 hover:text-white hover:bg-gray-800 transition-colors"
          >
            <Home className="w-4 h-4" />
            <span>Về trang chủ</span>
          </NavLink>
          <button
            onClick={handleLogout}
            className="w-full flex items-center gap-2.5 px-4 py-2.5 rounded-xl text-xs text-rose-400 hover:text-rose-300 hover:bg-gray-800 transition-colors"
          >
            <LogOut className="w-4 h-4" />
            <span>Đăng xuất</span>
          </button>
        </div>
      </aside>

      {/* Main Content Area */}
      <div className="flex-1 flex flex-col min-w-0">
        {/* Topbar */}
        <header className="sticky top-0 z-30 min-h-16 bg-white border-b border-gray-200 px-4 md:px-6 flex items-center justify-between gap-3">
          <div className="md:hidden flex items-center gap-2">
            <select aria-label="Điều hướng quản trị" className="max-w-40 rounded-md border border-gray-200 p-2 text-sm"
              value={navItems.find(item => item.end ? location.pathname === item.to : location.pathname.startsWith(item.to))?.to ?? ''}
              onChange={event => { if (event.target.value) navigate(event.target.value); }}>
              <option value="" disabled>Điều hướng</option>
              {navItems.map(item => <option key={item.to} value={item.to}>{item.label}</option>)}
            </select>
          </div>

          <div className="flex items-center gap-4 ml-auto">
            <div className="text-right">
              <span className="text-xs font-bold text-gray-900 block">{user?.fullName || 'Admin'}</span>
              <span className="text-[10px] text-gray-500">{user?.email}</span>
            </div>
            <div className="w-9 h-9 rounded-full bg-rose-100 text-rose-600 font-bold flex items-center justify-center text-sm">
              {user?.fullName?.charAt(0) || 'A'}
            </div>
          </div>
        </header>

        {/* Main nested route content */}
        <main className="flex-1 p-6 md:p-8 overflow-y-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
};

export default AdminLayout;
