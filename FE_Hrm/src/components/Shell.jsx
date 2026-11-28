import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom';
import { Bell, CalendarRange, ChevronLeft, ChevronRight, LayoutDashboard, LogOut, MapPin, Menu, Moon, Search, Sun, UsersRound } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { adminNavigation, paths, selfNavigation } from '../routes';
import { Avatar, Resource } from './Primitives';
import DialogModal from './DialogModal';
import { hrmApi } from '../api/hrm-api';
import { useResource } from '../hooks/use-resource';

function setting(key, fallback) {
  try { return localStorage.getItem('hrm:' + key) || fallback; } catch { return fallback; }
}
function remember(key, value) {
  try { localStorage.setItem('hrm:' + key, value); } catch { /* Preferences are optional storage. */ }
}

export default function Shell({ admin }) {
  const auth = useAuth();
  const location = useLocation();
  const navigation = admin ? adminNavigation : selfNavigation;
  const [skin, setSkin] = useState(() => setting('theme', 'light'));
  const [rail, setRail] = useState(() => setting('rail', 'wide'));
  const [drawer, setDrawer] = useState(false);
  const [search, setSearch] = useState(false);
  const [notifications, setNotifications] = useState(false);
  const name = auth.account?.fullName || auth.account?.userName || auth.account?.email || 'Tài khoản OnePortal';

  useEffect(() => {
    document.documentElement.dataset.theme = skin;
    remember('theme', skin);
  }, [skin]);

  useEffect(() => {
    function onKey(event) {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        if (!document.querySelector('dialog[open]')) setSearch(true);
      }
    }
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, []);

  const menu = close => <nav className="navigation" aria-label="Điều hướng HRM">
    {navigation.map(group => <div className="nav-group" key={group.title}>
      <div className="nav-heading">{group.title}</div>
      {group.items.map(([url, label, Icon]) => <NavLink key={url} to={url} end={url === paths.me || url === paths.admin}
        aria-label={label} title={label} className="nav-link" onClick={close}><Icon /><span>{label}</span></NavLink>)}
    </div>)}
    <div className="nav-group"><div className="nav-heading">Không gian HRM</div>
      {admin ? <NavLink to={paths.me} className="nav-link" title="Cổng nhân viên" aria-label="Cổng nhân viên" onClick={close}><UsersRound /><span>Cổng nhân viên</span></NavLink>
        : auth.role === 'Admin' && <NavLink to={paths.admin} className="nav-link" title="Quản trị HRM" aria-label="Quản trị HRM" onClick={close}><LayoutDashboard /><span>Quản trị HRM</span></NavLink>}
    </div>
  </nav>;

  return <div className={'app-shell ' + (rail === 'compact' ? 'is-compact' : '')}>
    <aside className="sidebar">
      <div className="brand-row">
        <Brand to={admin ? paths.admin : paths.me} workspace={auth.context?.tenantName || auth.key} />
        <button className="rail-toggle icon-button" aria-label={rail === 'wide' ? 'Thu gọn menu' : 'Mở rộng menu'} onClick={() => {
          const next = rail === 'wide' ? 'compact' : 'wide'; setRail(next); remember('rail', next);
        }}>{rail === 'wide' ? <ChevronLeft /> : <ChevronRight />}</button>
      </div>
      {menu()}
      <div className="sidebar-foot">
        <button type="button" className="nav-link" title="Đổi giao diện" onClick={() => setSkin(skin === 'light' ? 'dark' : 'light')}>
          {skin === 'light' ? <Moon /> : <Sun />}<span>{skin === 'light' ? 'Giao diện tối' : 'Giao diện sáng'}</span>
        </button>
        <div className="account"><Avatar name={name} /><div><strong>{name}</strong><small>{auth.role === 'Admin' ? 'Quản trị viên' : 'Nhân viên'}</small></div>
          <button type="button" className="icon-button" title="Đăng xuất" aria-label="Đăng xuất" onClick={auth.logout}><LogOut /></button>
        </div>
      </div>
    </aside>
    <div className="main-wrap">
      <header className="topbar">
        <div className="topbar-context"><button type="button" className="icon-button mobile-menu" onClick={() => setDrawer(true)} aria-label="Mở menu"><Menu /></button>
          <span className="topbar-workspace">{auth.context?.tenantName || auth.key}</span><ChevronRight size={15} aria-hidden="true" /><b>{admin ? 'Quản trị nhân sự' : 'Cổng nhân viên'}</b>
        </div>
        <div className="topbar-actions">
          <button type="button" className="button search-button" onClick={() => setSearch(true)} aria-label="Tìm phân hệ hoặc nhân viên"><Search /><span>Tìm nhanh</span><kbd>Ctrl K</kbd></button>
          {admin && <button type="button" className="icon-button bordered" onClick={() => setNotifications(true)} aria-label="Thông báo"><Bell /></button>}
        </div>
      </header>
      <main className="page" key={location.pathname}><Outlet /></main>
    </div>
    <div className="quick-bar">
      <NavLink to={admin ? paths.admin : paths.me} end><LayoutDashboard />Tổng quan</NavLink>
      <NavLink to={admin ? paths.timeline : paths.schedule}><CalendarRange />Lịch làm</NavLink>
      <NavLink to={paths.checkIn}><MapPin />Chấm công</NavLink>
      <button type="button" onClick={() => setDrawer(true)}><Menu />Menu</button>
    </div>
    {drawer && <DialogModal title="OnePortal HRM" onClose={() => setDrawer(false)} drawer>
      {menu(() => setDrawer(false))}
      <div className="action-row"><button className="button" onClick={() => setSkin(skin === 'light' ? 'dark' : 'light')}>{skin === 'light' ? 'Giao diện tối' : 'Giao diện sáng'}</button>
        <button className="button" onClick={auth.logout}><LogOut />Đăng xuất</button></div>
    </DialogModal>}
    {search && <CommandPalette navigation={navigation} admin={admin} onClose={() => setSearch(false)} />}
    {notifications && <Notifications onClose={() => setNotifications(false)} />}
  </div>;
}

export function Brand({ to, workspace }) {
  return <Link className="brand" to={to}><span className="brand-mark" aria-hidden="true"><UsersRound /></span>
    <span className="brand-text"><strong>OnePortal HRM</strong>{workspace && <small>{workspace}</small>}</span></Link>;
}

function CommandPalette({ navigation, admin, onClose }) {
  const [query, setQuery] = useState('');
  const trimmed = query.trim();
  const employees = useResource(signal => hrmApi.employees({ search: trimmed, pageSize: 6 }, signal), trimmed, admin && trimmed.length >= 2);
  const modules = navigation.flatMap(group => group.items).filter(([, label]) => label.toLocaleLowerCase('vi').includes(trimmed.toLocaleLowerCase('vi')));
  return <DialogModal title="Tìm nhanh" onClose={onClose}>
    <label className="search-input"><Search /><input autoFocus value={query} onChange={event => setQuery(event.target.value)} placeholder="Tên phân hệ, họ tên hoặc mã nhân viên" aria-label="Từ khóa" /></label>
    <div className="command-results">
      {modules.map(([url, title, Icon]) => <Link key={url} to={url} onClick={onClose}><Icon />{title}</Link>)}
      <Resource resource={employees}>{items => items.map(row => <Link key={row.id} to={paths.employees + '/' + row.id} onClick={onClose}>
        <Avatar name={row.fullName} />{row.fullName}<small>{row.employeeCode}</small></Link>)}</Resource>
      {!modules.length && !employees.loading && !employees.error && !(employees.data?.length) && <p className="muted">Không có kết quả</p>}
    </div>
  </DialogModal>;
}

function Notifications({ onClose }) {
  const dashboard = useResource(signal => hrmApi.dashboard({}, signal), 'notifications');
  return <DialogModal title="Thông báo" onClose={onClose}><Resource resource={dashboard}>{data => <div className="stack">
    <Link to={paths.leaves + '?status=Pending'} onClick={onClose}>{data.pendingRequests} đơn đang chờ xử lý</Link>
    {data.announcements.map(row => <div key={row.id}><strong>{row.title}</strong><p className="muted">{row.summary}</p></div>)}
  </div>}</Resource></DialogModal>;
}
