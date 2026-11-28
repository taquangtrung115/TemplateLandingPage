import { useCallback, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { travelApi } from '../api/travel-api.js';
import TourCards from '../components/TourCards.jsx';
import TravelSearch from '../components/TravelSearch.jsx';
import { useResource } from '../hooks/use-resource.js';
import { paths, withQuery } from '../routes/paths.js';

const slides = [
  { title: 'Welcome to Bangkok', place: 'Bangkok', image: 'bangkok-skyline', note: 'Một buổi chiều bên dòng Chao Phraya.' },
  { title: 'Dọc miền di sản', place: 'Hội An', image: 'hoian', note: 'Theo những con ngõ nhỏ qua phố cổ.' },
  { title: 'Đi về phía núi', place: 'Sa Pa', image: 'sapa', note: 'Qua bản làng và thung lũng Mường Hoa.' },
];

export function Home() {
  const [slide, setSlide] = useState(0);
  const navigate = useNavigate();
  const load = useCallback(signal => travelApi.search({ size: 8 }, signal), []);
  const featured = useResource(load, 'featured');
  const active = slides[slide];
  return <>
    <section className="hero" aria-label="Điểm đến nổi bật">
      <div className="hero-media" key={active.image}><img src={'/travel/' + active.image + '.webp'} alt="" fetchPriority="high" /></div>
      <div className="hero-light" />
      <div className="hero-copy">
        <h1>{active.title}</h1>
        <p>{active.note}</p>
      </div>
      <div className="slide-rail" aria-label="Chọn điểm đến">
        {slides.map((item, index) => <button key={item.image} type="button" onClick={() => setSlide(index)}
          aria-label={item.place} aria-pressed={index === slide}><img src={'/travel/' + item.image + '.webp'} alt="" /></button>)}
      </div>
    </section>
    <section className="shell home-body">
      <TravelSearch onSearch={data => navigate(withQuery(paths.tours, data))} />
      <div className="section-title"><h2>Chọn chuyến đi tiếp theo</h2>
        <Link className="text-link" to={paths.tours}>Xem tất cả tour</Link></div>
      {featured.loading && <p role="status">Đang tải các chuyến đi…</p>}
      {featured.error && <p className="notice" role="alert">{featured.error}</p>}
      {featured.data && <TourCards items={featured.data.items} />}
    </section>
  </>;
}

export function Explore() {
  const [params, setParams] = useSearchParams();
  const key = params.toString();
  const load = useCallback(signal => travelApi.search(Object.fromEntries(new URLSearchParams(key)), signal), [key]);
  const search = useResource(load, key);
  const filters = Object.fromEntries(params);
  const selected = { from: filters.from, to: filters.to, guests: filters.guests };
  const tripQuery = withQuery('', selected);
  const page = Number(filters.page || '1');
  return <section className="shell standard-page">
    <p className="eyebrow">Chuyến đi có hướng dẫn viên</p><h1>Khám phá tour</h1>
    <TravelSearch key={key} defaults={filters} expanded onSearch={data => setParams(Object.entries(data).filter(([, value]) => value !== ''))} />
    {search.loading && <p role="status">Đang tìm tour…</p>}
    {search.error && <p className="notice" role="alert">{search.error}</p>}
    {search.data && <>
      <p className="muted">{search.data.total} tour</p><TourCards items={search.data.items} params={tripQuery} />
      {search.data.total > 12 && <nav className="pager" aria-label="Phân trang tour">
        <button className="subtle" disabled={page <= 1} onClick={() => setParams({ ...filters, page: page - 1 })}>Trang trước</button>
        <span>Trang {page}</span><button className="subtle" disabled={page * 12 >= search.data.total}
          onClick={() => setParams({ ...filters, page: page + 1 })}>Trang sau</button>
      </nav>}
    </>}
  </section>;
}
