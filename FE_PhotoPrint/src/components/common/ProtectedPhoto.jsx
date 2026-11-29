import { useEffect, useState } from 'react';
import { loadProtectedPhoto } from '../../api/photoUploadApi';

export default function ProtectedPhoto({ src, alt, className, fileName }) {
  const [state, setState] = useState({ src: null, url: null, failed: false });
  useEffect(() => {
    if (!src) return;
    const controller = new AbortController();
    let objectUrl;
    loadProtectedPhoto(src, controller.signal).then(url => {
      if (controller.signal.aborted) {
        if (url?.startsWith('blob:')) URL.revokeObjectURL(url);
        return;
      }
      objectUrl = url;
      setState({ src, url, failed: !url });
    }).catch(() => {
      if (!controller.signal.aborted) setState({ src, url: null, failed: true });
    });
    return () => {
      controller.abort();
      if (objectUrl?.startsWith('blob:')) URL.revokeObjectURL(objectUrl);
    };
  }, [src]);
  if (!src) return null;
  if (state.src !== src) return <span className="muted">Đang tải ảnh…</span>;
  if (state.failed || !state.url) return <span className="muted">Không tải được ảnh.</span>;
  return <div>
    <img src={state.url} alt={alt} className={className} loading="lazy" />
    <a className="text-link" href={state.url} download={fileName || 'anh-goc'}>Tải ảnh gốc</a>
  </div>;
}
