import { useLayoutEffect, useRef } from 'react';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import ScanRevealModel from './ScanRevealModel';
import GlassCursor from './GlassCursor';
import { imageUrl } from '../../utils/format';

const mod = (number, size) => ((number % size) + size) % size;

export default function SpatialTryOnStage({ products, active, onSelect }) {
  const stage = useRef(null);
  const cards = useRef([]);
  const visible = useRef(active);
  const travel = useRef({ position: active, target: active, gesture: null, selected: onSelect, suppressClick: false });
  const loop = products.length > 1 ? Array.from({ length: Math.ceil(10 / products.length) * products.length }, (_, index) => products[index % products.length]) : products;
  const current = products[active] ?? products[0];

  useLayoutEffect(() => {
    travel.current.selected = onSelect;
    if (visible.current === active) return;
    visible.current = active;
    const state = travel.current;
    state.target += mod(active - state.target + products.length / 2, products.length) - products.length / 2;
  }, [active, onSelect, products.length]);

  useLayoutEffect(() => {
    let frame;
    const element = stage.current;
    const motion = matchMedia('(prefers-reduced-motion: reduce)');
    const state = travel.current;
    let wheel = 0;
    let wheelAt = 0;
    let frameTime = 0;
    const go = amount => { state.target = Math.round(state.target) + amount; };
    const observer = new ResizeObserver(entries => { state.width = entries[0].contentRect.width; });
    state.width = element.clientWidth;
    observer.observe(element);
    function draw(now) {
      const width = state.width;
      const reduced = motion.matches;
      const step = Math.min(width * .15, 169);
      const elapsed = frameTime ? Math.min(3, (now - frameTime) / 16.67) : 1;
      frameTime = now;
      state.position += (state.target - state.position) * (reduced ? 1 : 1 - Math.pow(.89, elapsed));
      const nearest = mod(Math.round(state.position), products.length);
      if (nearest !== visible.current && Math.abs(state.target - state.position) < .32 && !state.gesture) {
        visible.current = nearest;
        state.selected(nearest);
      }
      const half = loop.length / 2;
      cards.current.forEach((card, index) => {
        if (!card) return;
        const u = mod(index - state.position + half, loop.length) - half;
        const distance = Math.abs(u);
        const x = u * step;
        const depth = -Math.min(330, distance * distance * 24);
        const rotation = -u * 11;
        const bob = reduced ? 0 : Math.sin(now / 1050 + index * .8) * 3;
        card.style.transform = 'perspective(1300px) translate(-50%, -50%) translate3d(' + x + 'px,' + (Math.min(92, distance * distance * 6) + bob) + 'px,' + depth + 'px) rotateY(' + rotation + 'deg)';
        card.style.opacity = String(Math.max(0, 1 - distance * .19));
        card.style.filter = distance > 2 ? 'blur(' + Math.min(3, distance - 1.5) + 'px)' : '';
        card.style.zIndex = String(20 - Math.floor(distance * 3));
        card.style.pointerEvents = distance > 3.4 ? 'none' : '';
        const tab = distance < 3.1 && (index < products.length || distance < .45);
        if (card.tabIndex !== (tab ? 0 : -1)) card.tabIndex = tab ? 0 : -1;
      });
      frame = requestAnimationFrame(draw);
    }
    function onWheel(event) {
      if (event.ctrlKey || products.length < 2) return;
      event.preventDefault();
      if (event.timeStamp - wheelAt > 180) wheel = 0;
      wheelAt = event.timeStamp;
      wheel += (Math.abs(event.deltaX) > Math.abs(event.deltaY) ? event.deltaX : event.deltaY) * (event.deltaMode === 1 ? 16 : 1);
      if (Math.abs(wheel) < 60) return;
      go(Math.sign(wheel));
      wheel = 0;
    }
    element.addEventListener('wheel', onWheel, { passive: false });
    draw(performance.now());
    return () => { cancelAnimationFrame(frame); observer.disconnect(); element.removeEventListener('wheel', onWheel); };
  }, [products.length, loop.length]);

  function start(event) {
    if (products.length < 2 || event.button !== 0 || event.target.closest('.stage-arrow')) return;
    const state = travel.current;
    state.suppressClick = false;
    state.gesture = { x: event.clientX, previousX: event.clientX, at: event.timeStamp, position: state.target, speed: 0, dragged: false };
  }

  function move(event) {
    const state = travel.current;
    const gesture = state.gesture;
    if (!gesture) return;
    const delta = event.clientX - gesture.x;
    if (!gesture.dragged && Math.abs(delta) < 6) return;
    if (!gesture.dragged) event.currentTarget.setPointerCapture(event.pointerId);
    gesture.dragged = true;
    gesture.speed = (event.clientX - gesture.previousX) / Math.max(8, event.timeStamp - gesture.at);
    gesture.at = event.timeStamp;
    gesture.previousX = event.clientX;
    state.target = gesture.position - delta / Math.max(48, stage.current.clientWidth * .15);
  }

  function finish(event) {
    const state = travel.current;
    const gesture = state.gesture;
    if (!gesture) return;
    state.gesture = null;
    state.suppressClick = gesture.dragged;
    if (event.currentTarget.hasPointerCapture(event.pointerId)) event.currentTarget.releasePointerCapture(event.pointerId);
    const velocity = event.timeStamp - gesture.at < 80 ? gesture.speed : 0;
    state.target = Math.round(state.target - Math.max(-2, Math.min(2, velocity)) * .9);
    if (gesture.dragged) setTimeout(() => { state.suppressClick = false; }, 0);
  }

  const shift = amount => { travel.current.target = Math.round(travel.current.target) + amount; };
  return <section ref={stage} tabIndex={0} aria-label="Vòng thử đồ. Dùng phím trái và phải để chuyển sản phẩm."
    className="tryon-stage" onPointerDown={start} onPointerMove={move} onPointerUp={finish} onPointerCancel={finish}
    onPointerLeave={() => { if (travel.current.gesture && !travel.current.gesture.dragged) travel.current.gesture = null; }}
    onKeyDown={event => {
      if (!['ArrowLeft', 'ArrowRight'].includes(event.key) || products.length <= 1) return;
      event.preventDefault();
      shift(event.key === 'ArrowLeft' ? -1 : 1);
    }}>
    <ScanRevealModel product={current} />
    <div className="arc">{loop.map((product, index) => <button key={product.id + ':' + index}
      ref={element => { cards.current[index] = element; }} className="arc-card vf-glass" type="button"
      title={product.name} aria-label={'Thử ' + product.name} tabIndex={-1}
      onClick={event => {
        if (travel.current.suppressClick && event.detail !== 0) return;
        const state = travel.current;
        state.target += mod(index - state.target + loop.length / 2, loop.length) - loop.length / 2;
      }}>
      {product.tryOnEnabled ? <span className="garment-sprite" style={{ backgroundPosition: product.tryOnGarmentX + '% ' + product.tryOnGarmentY + '%' }} />
        : <img src={imageUrl(product.thumbnailUrl)} alt="" draggable="false" />}
      <span className="arc-sheen" />
    </button>)}</div>
    {products.length > 1 && <>
      <button type="button" className="stage-arrow arrow-left vf-glass" aria-label="Sản phẩm trước" onClick={() => shift(-1)}><ArrowLeft size={20} /></button>
      <button type="button" className="stage-arrow arrow-right vf-glass" aria-label="Sản phẩm tiếp theo" onClick={() => shift(1)}><ArrowRight size={20} /></button>
    </>}
    <GlassCursor stage={stage} />
  </section>;
}
