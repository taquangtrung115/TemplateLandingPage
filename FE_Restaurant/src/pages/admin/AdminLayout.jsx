import React, { useEffect, useState } from 'react';
import { ArrowUpRight, CalendarDays, ClipboardList, LayoutGrid, LogOut, Package, Utensils } from 'lucide-react';
import { Link, NavLink, Outlet } from 'react-router-dom';
import { restaurantApi } from '../../api/restaurant-api.js';
import { Field, Notice, ResourceState } from '../../components/Fields.jsx';
import { useAction } from '../../hooks/useAction.js';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { routes } from '../../utils/routes.js';
import { APP_KEY, readSession, staffSessionExpired, workspaceKey, writeSession } from '../../utils/workspace.js';

const nav = [
  [routes.floor, 'Sơ đồ bàn', LayoutGrid],
  [routes.admin, vi.admin.reservations, CalendarDays],
  [routes.catalogs, vi.admin.catalog, Utensils],
  [routes.stock, vi.admin.stock, Package],
  [routes.sales, vi.admin.sales, ClipboardList],
];

function Login({ start }) {
  const action = useAction();

  function submit(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    void action.run(async () => {
      const payload = await restaurantApi.login({ email: form.get('email'), password: form.get('password') });
      if (!payload?.token) throw new Error(vi.admin.missingSession);
      start(payload.token);
    });
  }

  return <div className="login-wrap">
    <Link className="wordmark" to={routes.home}><span className="brand-mark" aria-hidden="true" />{vi.brand}</Link>
    <form className="admin-panel login-form" onSubmit={submit}>
      <h1>{vi.admin.login}</h1>
      <p>{vi.admin.loginIntro}</p>
      <Field label={vi.admin.email}><input type="email" name="email" autoComplete="username" required /></Field>
      <Field label={vi.admin.password}><input type="password" name="password" autoComplete="current-password" required /></Field>
      <Notice error={action.error} />
      <button type="submit" className="button" disabled={action.pending}>{action.pending ? vi.common.waiting : vi.admin.login}</button>
    </form>
  </div>;
}

function Workspace({ token, logout }) {
  const access = useResource(signal => restaurantApi.context(token, signal), token);
  const allowed = access.data?.appKey === APP_KEY && access.data?.role === 'Admin';

  useEffect(() => {
    if (access.data) document.title = vi.admin.title + ' · ' + vi.brand;
    return () => { document.title = vi.brand + ' · ' + vi.nav.menu; };
  }, [access.data]);

  if (!allowed) return <div className="login-wrap">
    <ResourceState resource={access} />
    {access.data && <Notice error={vi.admin.accessDenied} />}
    <button type="button" className="button button-secondary" onClick={logout}>{vi.admin.logout}</button>
  </div>;

  return <div className="admin-shell">
    <aside className="admin-sidebar">
      <Link className="wordmark" to={routes.admin}><span className="brand-mark" aria-hidden="true" />{vi.brand}</Link>
      <span className="workspace-label">{access.data.tenantName || workspaceKey()}</span>
      <nav aria-label={vi.admin.title}>
        {nav.map(([route, label, Icon]) => <NavLink key={route} to={route} end><Icon size={18} />{label}</NavLink>)}
      </nav>
      <div className="admin-sidebar-footer">
        <Link to={routes.home}><ArrowUpRight size={18} />{vi.admin.home}</Link>
        <button type="button" onClick={logout}><LogOut size={18} />{vi.admin.logout}</button>
      </div>
    </aside>
    <main className="admin-main"><Outlet /></main>
  </div>;
}

export default function AdminLayout() {
  const [token, setToken] = useState(() => readSession('staff'));

  useEffect(() => {
    const refresh = () => setToken(readSession('staff'));
    window.addEventListener(staffSessionExpired, refresh);
    return () => window.removeEventListener(staffSessionExpired, refresh);
  }, []);

  function start(value) {
    writeSession('staff', value);
    setToken(value);
  }

  return token ? <Workspace token={token} logout={() => start('')} /> : <Login start={start} />;
}
