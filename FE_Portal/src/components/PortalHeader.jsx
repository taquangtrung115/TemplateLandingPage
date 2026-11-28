import React, { useEffect, useRef } from 'react';
import PortalLink from './PortalLink';
import { AdminPath, PlatformPath, workspacePath } from '../routes/portal-routes';

export default function PortalHeader({ navigate, platform, workspace, apps = [], activeApp, children }) {
  const appNav = useRef(null);
  useEffect(() => {
    const nav = appNav.current;
    const current = nav?.querySelector('[aria-current="page"]');
    if (!current) return;
    const item = current.getBoundingClientRect();
    const visible = nav.getBoundingClientRect();
    if (item.left < visible.left) nav.scrollLeft -= Math.ceil(visible.left - item.left);
    if (item.right > visible.right) nav.scrollLeft += Math.ceil(item.right - visible.right) + 2;
  }, [activeApp]);

  function closeMenu(event) {
    if (event.key !== 'Escape' || !event.currentTarget.open) return;
    event.currentTarget.open = false;
    event.currentTarget.querySelector('summary')?.focus();
  }

  return <header className="portal-header">
    <div className="portal-header-inner">
      <PortalLink className="portal-brand" href="/" navigate={navigate}>OnePortal</PortalLink>
      {workspace && <PortalLink className="portal-workspace-link" href={workspacePath(workspace.key)} navigate={navigate} title={workspace.name}>{workspace.name}</PortalLink>}
      {activeApp ? <nav ref={appNav} className="portal-app-nav" aria-label="Ứng dụng của workspace">
        {apps.map(app => <PortalLink key={app.key} href={workspacePath(workspace.key, app.key, AdminPath)} navigate={navigate}
          aria-current={app === activeApp ? 'page' : undefined}>{app.name}</PortalLink>)}
      </nav> : <nav className="portal-app-nav" aria-label="Điều hướng chính">
        <PortalLink href="/" navigate={navigate} aria-current={!platform && !workspace ? 'page' : undefined}>Workspace</PortalLink>
        <PortalLink href={PlatformPath} navigate={navigate} aria-current={platform ? 'page' : undefined}>Quản trị nền tảng</PortalLink>
      </nav>}
      {children && <details className="portal-link-menu" onKeyDown={closeMenu} onBlur={event => {
        if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false;
      }}>
        <summary>Liên kết</summary>
        <div className="portal-link-menu-panel">{children}</div>
      </details>}
    </div>
  </header>;
}
