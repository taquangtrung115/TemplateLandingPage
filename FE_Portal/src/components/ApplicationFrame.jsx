import React, { useEffect, useRef, useState } from 'react';
import { readEmbeddedLocation } from '../routes/portal-routes';

export default function ApplicationFrame({ app, src, onRouteChange }) {
  // #region Embedded document
  const frame = useRef(null);
  const [loadedSrc, setLoadedSrc] = useState(null);
  const [failedSrc, setFailedSrc] = useState(null);
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    if (!src || loadedSrc === src) return undefined;
    const timer = window.setTimeout(() => setFailedSrc(src), 10000);
    return () => window.clearTimeout(timer);
  }, [src, loadedSrc, retry]);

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
      {failedSrc === src && <div className="portal-state" role="alert">
        <p>Trang nhúng phản hồi chậm.</p>
        <button type="button" onClick={() => { setFailedSrc(null); setLoadedSrc(null); setRetry(value => value + 1); }}>Thử tải lại</button>
        {' '}<a href={src} target="_blank" rel="noopener noreferrer">Mở trực tiếp</a>
      </div>}
      <iframe
        key={retry}
        ref={frame}
        title={app.name}
        src={src}
        onLoad={() => { setLoadedSrc(src); setFailedSrc(null); }}
        onError={() => setFailedSrc(src)}
        sandbox={onRouteChange
          ? 'allow-scripts allow-forms allow-same-origin allow-downloads allow-popups allow-popups-to-escape-sandbox'
          : 'allow-scripts allow-forms allow-same-origin allow-popups allow-popups-to-escape-sandbox'}
        allow={app.key === 'hrm' ? "geolocation 'src'" : undefined}
        referrerPolicy="strict-origin"
      />
    </section>
  );
}
