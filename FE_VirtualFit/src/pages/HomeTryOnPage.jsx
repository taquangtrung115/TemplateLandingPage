import { useEffect, useLayoutEffect, useRef, useState, useCallback } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { catalogApi } from '../api/virtualFitApi';
import { paths } from '../routes/paths';
import { RequestState } from '../components/Common';
import SpatialTryOnStage from '../components/tryon/SpatialTryOnStage';
import GlassBuyDock from '../components/tryon/GlassBuyDock';
import useRequest from '../hooks/useRequest';

function CategoryTabs({ categories, current, onSelect }) {
  const tabs = useRef(null);
  const selected = useRef(null);
  useLayoutEffect(() => {
    const area = tabs.current;
    const align = () => {
      if (!selected.current) return;
      area.style.setProperty('--tab-x', selected.current.offsetLeft + 'px');
      area.style.setProperty('--tab-width', selected.current.offsetWidth + 'px');
    };
    const observer = new ResizeObserver(align);
    observer.observe(area);
    align();
    return () => observer.disconnect();
  }, [current, categories.length]);
  return <nav ref={tabs} aria-label="Danh mục thử đồ" className="studio-tabs vf-glass">
    <span className="tab-pill" aria-hidden="true" />
    {categories.map(row => <button type="button" key={row.id} ref={row.slug === current ? selected : null} aria-pressed={row.slug === current}
      onClick={() => onSelect(row.slug)}>{row.name}</button>)}
  </nav>;
}

export default function HomeTryOnPage() {
  const [searchParams] = useSearchParams();
  const slug = searchParams.get('product');
  const room = useRef(null);
  const categories = useRequest(catalogApi.categories);
  const highlighted = useRequest(useCallback(signal => slug ? catalogApi.product(slug, signal) : Promise.resolve(null), [slug]));
  const [selectedCategory, setSelectedCategory] = useState(null);
  const [selection, setSelection] = useState(null);
  const category = selectedCategory || categories.data?.find(row => row.id === highlighted.data?.categoryId)?.slug
    || categories.data?.find(row => row.slug === 'tops')?.slug || categories.data?.[0]?.slug;
  const products = useRequest(useCallback(signal => category ? catalogApi.products({ categorySlug: category, pageSize: 60 }, signal) : Promise.resolve(null), [category]));

  useEffect(() => {
    if (!matchMedia('(pointer: fine)').matches || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const element = room.current;
    const move = event => {
      element.style.setProperty('--room-x', ((event.clientX / window.innerWidth - .5) * -15) + 'px');
      element.style.setProperty('--room-y', ((event.clientY / window.innerHeight - .5) * -10) + 'px');
    };
    window.addEventListener('pointermove', move, { passive: true });
    return () => window.removeEventListener('pointermove', move);
  }, []);

  const known = products.data?.items || [];
  const arc = category === 'tops' && slug !== 'navy-crew-tee' && known.some(row => row.tryOnEnabled) ? known.filter(row => row.tryOnEnabled) : known;
  const index = selection && selection.category === category ? Math.min(selection.index, arc.length - 1) : Math.max(0, arc.findIndex(row => row.slug === slug));

  return <main className="studio" aria-label="VirtualFit Spatial Try-On Studio">
    <div ref={room} className="room" aria-hidden="true" />
    <div className="ghost-fit" aria-hidden="true"><span>F</span><span>I</span><span>T</span></div>
    <RequestState result={categories}>
      {categories.data?.length > 0 && <CategoryTabs categories={categories.data} current={category} onSelect={value => {
        setSelection({ category: value, index: 0 });
        setSelectedCategory(value);
      }} />}
      <RequestState result={highlighted}>
        <RequestState result={products}>
          {arc.length > 0 ? <>
            <SpatialTryOnStage key={category + ':' + slug} products={arc} active={Math.max(0, index)} onSelect={value => setSelection({ category, index: value })} />
            <GlassBuyDock product={arc[Math.max(0, index)]} />
          </> : <div className="studio-state vf-glass">Danh mục chưa có sản phẩm. <Link to={paths.shop}>Mở cửa hàng</Link></div>}
        </RequestState>
      </RequestState>
    </RequestState>
  </main>;
}
