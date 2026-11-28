import { useCallback } from 'react';
import { useResource } from '../hooks/use-resource.js';
import { loadCredits } from '../api/credits-service.js';

export default function Credits() {
  const load = useCallback(signal => loadCredits(signal), []);
  const credits = useResource(load, 'credits');
  return <section className="shell standard-page">
    <h1>Nguồn ảnh</h1>
    {credits.error && <p className="notice" role="alert">{credits.error}</p>}
    <ul className="credit-list">{credits.data?.map(photo => <li key={photo.file}>
      <img src={'/travel/' + photo.file} alt="" loading="lazy" />
      <div><a href={photo.source}>{photo.title}</a><p>{photo.author} · <a href={photo.licenseUrl}>{photo.license}</a></p><small>Đã đổi kích thước và chuyển sang WebP</small></div>
    </li>)}</ul>
  </section>;
}
