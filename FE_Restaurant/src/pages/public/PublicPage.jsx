import React, { useState } from 'react';
import { ArrowDown, ArrowUpRight, Clock3, MapPin } from 'lucide-react';
import { Link } from 'react-router-dom';
import { restaurantApi } from '../../api/restaurant-api.js';
import { Picture } from '../../components/Picture.jsx';
import { ResourceState } from '../../components/Fields.jsx';
import { useResource } from '../../hooks/useResource.js';
import { vi } from '../../i18n/vi.js';
import { currency, minuteLabel } from '../../models/restaurant.js';
import { routes } from '../../utils/routes.js';
import BookingSection from './BookingSection.jsx';

function Menu({ resource }) {
  const [category, setCategory] = useState('');
  const { data } = resource;
  const dishes = data?.dishes.filter(item => !category || item.categoryId === category) || [];

  return <section className="site-container section-pad" id="thuc-don">
    <div className="section-heading"><h2>{vi.nav.menu}</h2><p>{vi.public.menuIntro}</p></div>
    <ResourceState resource={resource} />
    {data && <>
      <div className="menu-filters" aria-label={vi.nav.menu}>
        {[{ id: '', name: vi.public.all }, ...data.categories].map(item =>
          <button key={item.id} type="button" aria-pressed={category === item.id} onClick={() => setCategory(item.id)}>{item.name}</button>)}
      </div>
      {dishes.length ? <div className="menu-grid">{dishes.map(dish => <article className="dish-card" key={dish.id}>
        <Picture src={dish.imagePath} alt={dish.name} className="dish-image" />
        <div className="dish-detail"><div><h3>{dish.name}</h3><p>{dish.description}</p></div><strong>{currency(dish.price)}</strong></div>
      </article>)}</div> : <p>{vi.public.emptyMenu}</p>}
    </>}
  </section>;
}

function Space({ tables }) {
  const areas = new Map();
  for (const table of tables) {
    const area = areas.get(table.area) || { name: table.area, count: 0, seats: 0 };
    area.count += 1;
    area.seats = Math.max(table.seats, area.seats);
    areas.set(table.area, area);
  }

  return <section className="space-section" id="khong-gian">
    <div className="site-container space-layout">
      <Picture src="/restaurant/san-quan.webp" alt={vi.public.spacePhoto} className="space-image" />
      <div className="space-copy">
        <h2>{vi.nav.space}</h2>
        <p>{vi.public.spaceIntro}</p>
        <ul>{[...areas.values()].map(area => <li key={area.name}>
          <strong>{area.name}</strong><span>{area.count} {vi.public.tables} · {area.seats} {vi.public.seats}/ {vi.admin.table.toLowerCase()}</span>
        </li>)}</ul>
        <a className="button button-secondary" href="#dat-ban">{vi.nav.book}<ArrowUpRight size={18} /></a>
      </div>
    </div>
  </section>;
}

export default function PublicPage() {
  const resource = useResource(restaurantApi.menu);
  const profile = resource.data?.profile;
  const tables = resource.data?.tables || [];
  const brand = profile?.name || vi.brand;
  const maxGuests = tables.reduce((max, table) => Math.max(max, table.seats), 0);

  return <div className="public-shell">
    <header className="site-header">
      <div className="site-container masthead">
        <a className="wordmark" href="#dau-trang"><span className="brand-mark" aria-hidden="true" />{brand}</a>
        <nav aria-label={brand}><a href="#thuc-don">{vi.nav.menu}</a><a href="#khong-gian">{vi.nav.space}</a><a href="#tra-cuu">{vi.nav.track}</a></nav>
        <a className="button" href="#dat-ban">{vi.nav.book}<ArrowUpRight size={18} /></a>
      </div>
    </header>
    <main id="dau-trang">
      <section className="hero site-container">
        <div className="hero-copy">
          <div>
            <h1>{vi.public.heroTitle}</h1>
            <p>{vi.public.heroBody}</p>
            <div className="hero-actions">
              <a className="button" href="#dat-ban">{vi.nav.book}<ArrowUpRight size={18} /></a>
              <a className="hero-link" href="#thuc-don">{vi.nav.menu}<ArrowDown size={16} /></a>
            </div>
          </div>
          {profile && <div className="hero-hours"><Clock3 size={17} />{minuteLabel(profile.opensAtMinute)} – {minuteLabel(profile.closesAtMinute)}</div>}
        </div>
        <Picture src="/restaurant/quay-nuong.webp" alt={vi.public.heroImage} className="hero-image" eager />
      </section>
      <Menu resource={resource} />
      <Space tables={tables} />
      <BookingSection profile={profile} maxGuests={maxGuests} />
    </main>
    <footer className="site-footer">
      <div className="site-container footer-grid">
        <a className="wordmark" href="#dau-trang"><span className="brand-mark" aria-hidden="true" />{brand}</a>
        <div>{profile?.address && <span><MapPin size={16} />{profile.address}</span>}{profile?.phone && <a href={'tel:' + profile.phone.replace(/[^+\d]/g, '')}>{profile.phone}</a>}</div>
        <div className="footer-links">
          <a href="/restaurant/credits.txt" target="_blank" rel="noreferrer">{vi.public.photoCredit}</a>
          <Link to={routes.admin}>{vi.nav.admin}<ArrowUpRight size={16} /></Link>
        </div>
      </div>
    </footer>
  </div>;
}
