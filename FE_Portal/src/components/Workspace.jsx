import React, { useCallback, useEffect, useState } from 'react';
import { Applications } from '../applications';
import { AdminPath, PlatformPath, isEmbeddedWorkspacePath, storefrontLocation, workspaceApplicationLinks, workspacePath } from '../routes/portal-routes';
import { getWorkspaceApplications } from '../services/workspace-service';
import ApplicationFrame from './ApplicationFrame';
import PortalHeader from './PortalHeader';
import PortalLink from './PortalLink';
import WorkspaceApplicationLinks from './WorkspaceApplicationLinks';

export default function Workspace({ route, navigate, syncEmbeddedPath }) {
  // #region Workspace applications
  const { tenantKey, appKey, subpath, suffix } = route;
  const [installation, setInstallation] = useState(null);
  const [error, setError] = useState('');
  const [revision, setRevision] = useState(0);
  const [embedded, setEmbedded] = useState(null);

  useEffect(() => {
    const controller = new AbortController();
    getWorkspaceApplications(tenantKey, controller.signal).then(value => {
      if (!controller.signal.aborted) setInstallation(value);
    }).catch(error => {
      if (!controller.signal.aborted) setError(error.message);
    });
    return () => controller.abort();
  }, [tenantKey, revision]);

  const installedApps = Applications.filter(app => installation?.appKeys.includes(app.key));
  const selectedApp = installedApps.find(app => app.key === appKey);
  const autoOpenApp = !appKey && installedApps.length === 1 ? installedApps[0] : null;
  const framePath = workspacePath(tenantKey, null, subpath || AdminPath, suffix);
  const src = selectedApp?.origin ? new URL(framePath, selectedApp.origin).href : null;
  const directLinks = selectedApp ? workspaceApplicationLinks(selectedApp, tenantKey) : null;
  const currentUrl = embedded?.src === src ? embedded.url : src;

  useEffect(() => {
    if (autoOpenApp) navigate(workspacePath(tenantKey, autoOpenApp.key, AdminPath, suffix), { replace: true });
  }, [autoOpenApp, navigate, suffix, tenantKey]);

  const handleEmbeddedRoute = useCallback(location => {
    const path = new URL(location.url).pathname.slice(('/t/' + location.tenantKey).length);
    if (!isEmbeddedWorkspacePath(appKey, path)) return;
    if (location.tenantKey !== tenantKey) {
      navigate(location.portalPath, { replace: true });
      return;
    }
    // The iframe already navigated. Update the shareable URL without reloading it.
    syncEmbeddedPath(location.portalPath);
    setEmbedded({ src, url: location.url });
  }, [appKey, navigate, src, syncEmbeddedPath, tenantKey]);

  const publicUrl = route.openUserPage ? directLinks?.user
    : subpath && !isEmbeddedWorkspacePath(appKey, subpath) && selectedApp?.origin
      ? storefrontLocation(selectedApp.origin, tenantKey, selectedApp.key, subpath, suffix) : null;
  useEffect(() => {
    if (publicUrl) window.location.replace(publicUrl);
  }, [publicUrl]);
  // #endregion

  function handleRetry() {
    setError('');
    setRevision(value => value + 1);
  }

  const header = <PortalHeader navigate={navigate} workspace={installation && { key: tenantKey, name: installation.tenantName }}
    apps={installedApps} activeApp={selectedApp}>
    {installation && <>
      {directLinks && <WorkspaceApplicationLinks appName={selectedApp.name} links={directLinks} />}
      {currentUrl && currentUrl !== directLinks?.admin && currentUrl !== directLinks?.user &&
        <a href={currentUrl} target="_blank" rel="noopener noreferrer">Mở trang đang xem <span aria-hidden="true">↗</span></a>}
      <PortalLink href={PlatformPath + '?view=store&tenant=' + encodeURIComponent(tenantKey)} navigate={navigate}>App Store</PortalLink>
      {selectedApp && <PortalLink href={PlatformPath} navigate={navigate}>Quản trị nền tảng</PortalLink>}
    </>}
  </PortalHeader>;

  if (error) return <>{header}
    <div className="portal-state">
      <p role="alert">{error}</p>
      <button type="button" onClick={handleRetry}>Thử lại</button>
    </div>
  </>;
  if (!installation || autoOpenApp) return <>{header}<p className="portal-state" role="status">Đang tải ứng dụng của workspace…</p></>;

  if (publicUrl) return <>{header}<div className="portal-state"><a href={publicUrl}>Mở trang riêng của {selectedApp.name}</a></div></>;

  return <>{header}
    <section className="portal-workspace" aria-label={installation.tenantName}>
      {selectedApp ? (
        <ApplicationFrame key={`${selectedApp.key}:${src}`} app={selectedApp} src={src} onRouteChange={handleEmbeddedRoute} />
      ) : (
        <div className="portal-state">
          {appKey && <p role="alert">Ứng dụng này chưa khả dụng trong workspace.</p>}
          {installedApps.length ? (
            <div className="app-list">
              <h1>Chọn ứng dụng</h1>
              {installedApps.map(app => (
                <article key={app.key} className="app-option">
                  <PortalLink href={workspacePath(tenantKey, app.key, AdminPath)} navigate={navigate}><strong>{app.name}</strong></PortalLink>
                  <p>{app.description}</p>
                  <WorkspaceApplicationLinks appName={app.name} links={workspaceApplicationLinks(app, tenantKey)} />
                </article>
              ))}
            </div>
          ) : (
            <p>Workspace chưa có ứng dụng sẵn sàng.</p>
          )}
        </div>
      )}
    </section>
  </>;
}
