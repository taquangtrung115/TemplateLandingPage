import { Link } from 'react-router-dom';
import { ArrowUpRight, MapPin } from 'lucide-react';
import { tourPath } from '../routes/paths.js';
import { money, statusText } from '../utils/presentation.js';

export default function TourCards({ items, params = '' }) {
  if (!items.length) return <p className="notice">Chưa có tour phù hợp với bộ lọc.</p>;
  return <div className="tour-grid">{items.map(tour => <Link className="tour-card" to={tourPath(tour.slug) + params} key={tour.id}>
    <div className="tour-photo">{tour.imageUrl && <img loading="lazy" src={tour.imageUrl} alt={tour.destination} />}<span>{statusText[tour.mode]}</span></div>
    <div className="tour-info">
      <div className="tour-meta"><MapPin size={15} aria-hidden="true" /> {tour.destination} <span>·</span> {tour.days} ngày</div>
      <h3>{tour.title}</h3><p>{tour.summary}</p>
      <div className="tour-price"><span>Từ <strong>{money(tour.price)}</strong> / khách</span><ArrowUpRight size={20} aria-hidden="true" /></div>
    </div>
  </Link>)}</div>;
}
