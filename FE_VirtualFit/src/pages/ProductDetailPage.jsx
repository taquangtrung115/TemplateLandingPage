import { useCallback, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, ScanLine, ShoppingBag } from 'lucide-react';
import { catalogApi } from '../api/virtualFitApi';
import { RequestState } from '../components/Common';
import ProductSelection from '../components/ProductSelection';
import { useCart } from '../contexts/CartContext';
import useRequest from '../hooks/useRequest';
import { paths } from '../routes/paths';
import { imageUrl, money } from '../utils/format';

function ProductDetail({ product }) {
  const images = [...new Set([product.thumbnailUrl, ...product.gallery].filter(Boolean))];
  const [index, setIndex] = useState(0);
  const navigate = useNavigate();
  const cart = useCart();

  return <article className="product-detail">
    <div className="gallery">
      <div className="product-photo"><img src={imageUrl(images[index])} alt={product.name} /></div>
      {images.length > 1 && <div className="gallery-thumbs">{images.map((image, imageIndex) =>
        <button key={image} aria-label={'Ảnh ' + (imageIndex + 1)} aria-pressed={index === imageIndex} onClick={() => setIndex(imageIndex)}>
          <img src={imageUrl(image)} alt="" />
        </button>)}</div>}
    </div>
    <div className="surface detail-copy stack">
      <p className="mono muted">{product.code}</p><h1>{product.name}</h1>
      <div className="button-row"><strong className="mono price">{money(product.basePrice)}</strong>
        {product.compareAtPrice > product.basePrice && <del className="mono muted">{money(product.compareAtPrice)}</del>}</div>
      {product.description && <p>{product.description}</p>}
      {product.tryOnEnabled && <Link to={paths.tryOn + '?product=' + encodeURIComponent(product.slug)} className="button subtle"><ScanLine size={18} /> Thử trên Spatial Arc</Link>}
      <ProductSelection product={product}>{sku => <div className="button-row">
        <button className="button subtle" disabled={!sku?.availableQty} onClick={() => cart.addProduct(product, sku)}><ShoppingBag size={18} /> Thêm vào giỏ</button>
        <button className="button primary" disabled={!sku?.availableQty} onClick={() => { cart.addProduct(product, sku, false); navigate(paths.checkout); }}>Đặt hàng ngay</button>
      </div>}</ProductSelection>
    </div>
  </article>;
}

export default function ProductDetailPage() {
  const { slug } = useParams();
  const result = useRequest(useCallback(signal => catalogApi.product(slug, signal), [slug]));
  return <main className="page">
    <Link className="back-link" to={paths.shop}><ArrowLeft size={16} /> Bộ sưu tập</Link>
    <RequestState result={result}>{result.data && <ProductDetail key={result.data.id} product={result.data} />}</RequestState>
  </main>;
}
