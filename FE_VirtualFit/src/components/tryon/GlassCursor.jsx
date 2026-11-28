import { useEffect, useRef } from 'react';

export default function GlassCursor({ stage }) {
  const cursor = useRef(null);
  useEffect(() => {
    const area = stage.current;
    const pointer = cursor.current;
    if (!area || !matchMedia('(pointer: fine)').matches || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const move = event => {
      if (event.pointerType !== 'mouse') return;
      const card = event.target.closest('.arc-card');
      const control = event.target.closest('button') && !card;
      pointer.classList.toggle('over-control', Boolean(control));
      pointer.textContent = card ? 'TRY ON' : control ? '' : 'DRAG';
      pointer.style.transform = 'translate3d(' + event.clientX + 'px,' + event.clientY + 'px,0) translate(-50%,-50%)';
      area.dataset.cursor = 'visible';
    };
    const leave = () => { delete area.dataset.cursor; };
    area.addEventListener('pointermove', move);
    area.addEventListener('pointerleave', leave);
    return () => {
      area.removeEventListener('pointermove', move);
      area.removeEventListener('pointerleave', leave);
      leave();
    };
  }, [stage]);
  return <div ref={cursor} className="glass-cursor vf-glass" aria-hidden="true" />;
}
