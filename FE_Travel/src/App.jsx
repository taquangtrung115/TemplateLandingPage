import { useCallback, useEffect } from 'react';
import { Link, NavLink, Route, Routes, useLocation } from 'react-router-dom';
import { Compass } from 'lucide-react';
import { travelApi } from './api/travel-api.js';
import { useResource } from './hooks/use-resource.js';
import { Explore, Home } from './pages/Explore.jsx';
import Tour from './pages/Tour.jsx';
import Booking from './pages/Booking.jsx';
import Support from './pages/Support.jsx';
import Credits from './pages/Credits.jsx';
import Operations from './pages/Operations.jsx';
import { paths } from './routes/paths.js';
import { notifyPortalNavigation } from './utils/workspace.js';

export default function App() {
  const location = useLocation();
  const onAdmin = location.pathname.startsWith(paths.admin);
  const home = location.pathname === paths.home;
  const settings = useResource(useCallback(signal => travelApi.settings(signal), []), onAdmin ? null : 'brand');
  const brand = settings.data?.brand || 'Krung Travel';

  useEffect(() => {
    notifyPortalNavigation();
    window.scrollTo(0, 0);
  }, [location.pathname, location.search]);

  return <>
    {!onAdmin && <header className={'site-header' + (home ? ' site-header-hero' : '')}>
      <div className="shell site-nav">
        <Link className="brand" to={paths.home}><Compass size={25} strokeWidth={1.45} aria-hidden="true" />{brand}</Link>
        <nav aria-label="Điều hướng khách du lịch">
          <NavLink to={paths.tours}>Khám phá</NavLink>
          <NavLink to={paths.booking}>Đặt tour của tôi</NavLink>
          <NavLink to={paths.support}>Hỗ trợ</NavLink>
        </nav>
      </div>
    </header>}
    <main>
      <Routes>
        <Route path={paths.home} element={<Home />} />
        <Route path={paths.tours} element={<Explore />} />
        <Route path={paths.tour} element={<Tour />} />
        <Route path={paths.booking} element={<Booking />} />
        <Route path={paths.support} element={<Support settings={settings} />} />
        <Route path={paths.credits} element={<Credits />} />
        <Route path={paths.admin} element={<Operations />} />
        <Route path={paths.adminSection} element={<Operations />} />
        <Route path="*" element={<section className="shell standard-page"><h1>Không tìm thấy trang</h1><Link to={paths.home}>Về trang chủ</Link></section>} />
      </Routes>
    </main>
    {!onAdmin && <footer className="site-footer"><div className="shell">
      <span>{brand}</span><nav aria-label="Liên kết cuối trang"><Link to={paths.support}>Hỗ trợ</Link><Link to={paths.credits}>Nguồn ảnh</Link><Link to={paths.admin}>Điều hành</Link></nav>
    </div></footer>}
  </>;
}
