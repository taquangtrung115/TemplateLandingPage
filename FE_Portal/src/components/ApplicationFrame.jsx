import React, { useEffect, useRef } from 'react';
import { readEmbeddedLocation } from '../routes/portal-routes';

export default function ApplicationFrame({ app, src, onRouteChange }) {
  // #region Embedded document
  const frame = useRef(null);

  useEffect(() => {
    if (!onRouteChange || !app.origin) return;

    function handleMessage(event) {
      if (event.origin !== app.origin || event.source !== frame.current?.contentWindow || event.data?.type !== 'oneportal:navigation') return;

      const location = readEmbeddedLocation(event.data.path, app.origin, app.key);
      if (!location) return;

      onRouteChange(location);
    }

    window.addEventListener('message', handleMessage);
    return () => window.removeEventListener('message', handleMessage);
  }, [app, onRouteChange]);
  // #endregion

  if (!src) return <div role="alert" className="portal-state">Chưa cấu hình địa chỉ ứng dụng {app.name}.</div>;

  return (
    <section className="portal-frame" aria-label={app.name}>
      <iframe
        ref={frame}
        title={app.name}
        src={src}
        sandbox={onRouteChange
          ? 'allow-scripts allow-forms allow-same-origin allow-downloads allow-popups allow-popups-to-escape-sandbox'
          : 'allow-scripts allow-forms allow-same-origin allow-popups allow-popups-to-escape-sandbox'}
        allow={app.key === 'hrm' ? "geolocation 'src'" : undefined}
        referrerPolicy="strict-origin"
      />
    </section>
  );
}
