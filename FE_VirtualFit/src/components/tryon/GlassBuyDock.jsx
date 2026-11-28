import { ArrowUpRight, ShoppingBag } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useCart } from '../../contexts/CartContext';
import { imageUrl, money } from '../../utils/format';
import { productPath } from '../../routes/paths';
import ProductSelection from '../ProductSelection';

export default function GlassBuyDock({ product }) {
  const cart = useCart();
  return <section className="buy-dock vf-glass" aria-label="Chọn sản phẩm đang thử">
    <div className="buy-product">
      <img src={imageUrl(product.thumbnailUrl)} alt="" />
      <div key={product.id} className="roll-text" aria-live="polite"><h1>{product.name}</h1><strong className="mono">{money(product.basePrice)}</strong></div>
    </div>
    <ProductSelection key={product.id} product={product}>{sku => <div className="buy-actions">
      <button type="button" className="button primary" disabled={!sku?.availableQty} onClick={() => cart.addProduct(product, sku)}><ShoppingBag size={18} /> Thêm vào giỏ</button>
      <Link className="button subtle" to={productPath(product.slug)}>Chi tiết <ArrowUpRight size={17} /></Link>
    </div>}</ProductSelection>
  </section>;
}
