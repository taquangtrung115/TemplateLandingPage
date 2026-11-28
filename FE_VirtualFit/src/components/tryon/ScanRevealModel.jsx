import { useLayoutEffect, useRef, useState } from 'react';
import { imageUrl } from '../../utils/format';

export default function ScanRevealModel({ product }) {
  const [current, setCurrent] = useState(product);
  const nextLayer = useRef(null);
  const grid = useRef(null);
  const line = useRef(null);

  useLayoutEffect(() => {
    if (current.id === product.id) return;
    if (!current.tryOnEnabled || !product.tryOnEnabled || matchMedia('(prefers-reduced-motion: reduce)').matches || !nextLayer.current?.animate) {
      setCurrent(product);
      return;
    }
    const timing = { duration: 950, easing: 'cubic-bezier(.65,0,.35,1)', fill: 'both' };
    const reveal = nextLayer.current.animate([{ clipPath: 'inset(0 0 100% 0)' }, { clipPath: 'inset(0 0 0 0)' }], timing);
    const scan = line.current.animate([{ transform: 'translateY(0)', opacity: 0 }, { opacity: 1, offset: .16 },
      { opacity: 1, offset: .85 }, { transform: 'translateY(var(--MH))', opacity: 0 }], timing);
    const lattice = grid.current.animate([{ opacity: 0 }, { opacity: .65, offset: .38 }, { opacity: 0 }], timing);
    reveal.finished.then(() => setCurrent(product)).catch(() => {});
    return () => { reveal.cancel(); scan.cancel(); lattice.cancel(); };
  }, [product, current]);

  if (!product.tryOnEnabled) return <div className="studio-preview vf-glass">
    <img src={imageUrl(product.thumbnailUrl)} alt={product.name} draggable="false" />
  </div>;

  return <div className="model" role="img" aria-label={'Mẫu thử ' + product.name}>
    <div className="model-sprite" style={{ backgroundPosition: (current.tryOnEnabled ? current.tryOnModelX : product.tryOnModelX) + '% 100%' }} />
    <div ref={nextLayer} className="model-sprite model-next" style={{ backgroundPosition: product.tryOnModelX + '% 100%' }} />
    <div ref={grid} className="scan-grid" /><div ref={line} className="scan-line" />
  </div>;
}
