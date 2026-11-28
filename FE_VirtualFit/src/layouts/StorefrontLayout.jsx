import { Boxes, ClipboardList, ScanLine, ShoppingBag, Store } from 'lucide-react';
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom';
import { useCart } from '../contexts/CartContext';
import CartDrawer from '../components/cart/CartDrawer';
import { paths } from '../routes/paths';

export default function StorefrontLayout() {
  const cart = useCart();
  const { pathname } = useLocation();
  const studio = pathname === paths.home || pathname === paths.tryOn;
  const quantity = cart.items.reduce((total, item) => total + item.quantity, 0);
  return <div className={studio ? 'storefront studio-layout' : 'storefront'}>
    <header className="store-header"><Link className="wordmark" to={paths.home}>VirtualFit<span> Studio</span></Link></header>
    <nav aria-label="Cửa hàng VirtualFit" className="rail vf-glass">
      <NavLink to={paths.home} className="icon-button" title="Try-On Studio" aria-label="Try-On Studio" end><ScanLine size={21} /></NavLink>
      <NavLink to={paths.shop} className="icon-button" title="Cửa hàng" aria-label="Cửa hàng"><Store size={21} /></NavLink>
      <button type="button" className="icon-button cart-toggle" title="Giỏ hàng" aria-label={'Giỏ hàng, ' + quantity + ' sản phẩm'}
        onClick={() => cart.setOpen(true)}><ShoppingBag size={21} />{quantity > 0 && <span>{quantity}</span>}</button>
      <NavLink to={paths.track} className="icon-button" title="Theo dõi đơn và hóa đơn" aria-label="Theo dõi đơn và hóa đơn"><ClipboardList size={21} /></NavLink>
      <NavLink to={paths.admin} className="icon-button" title="Quản trị" aria-label="Quản trị"><Boxes size={21} /></NavLink>
    </nav>
    <Outlet />
    {cart.open && <CartDrawer onClose={() => cart.setOpen(false)} />}
  </div>;
}
