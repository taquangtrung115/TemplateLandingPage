import { useCallback, useState } from 'react';
import { Link } from 'react-router-dom';
import { ScanLine, ShoppingBag } from 'lucide-react';
import { catalogApi } from '../api/virtualFitApi';
import { Field, FilterSelect, PageHeader, Pagination, RequestState } from '../components/Common';
import { useCart } from '../contexts/CartContext';
import useRequest from '../hooks/useRequest';
import { imageUrl, money } from '../utils/format';
import { paths, productPath } from '../routes/paths';

const defaults = { categorySlug: '', search: '', size: '', minPrice: '', maxPrice: '', sort: '', inStockOnly: false };

export default function CatalogPage() {
  const [form, setForm] = useState(defaults);
  const [filters, setFilters] = useState(defaults);
  const [page, setPage] = useState(1);
  const { addProduct } = useCart();
  const categories = useRequest(catalogApi.categories);
  const products = useRequest(useCallback(signal => catalogApi.products({
    ...Object.fromEntries(Object.entries(filters).filter(([, value]) => value !== '')), page, pageSize: 16,
  }, signal), [filters, page]));
  const set = (key, value) => setForm(current => ({ ...current, [key]: value }));
  const categoryOptions = Object.fromEntries((categories.data ?? []).map(row => [row.slug, row.name]));
  return <main className="page">
    <PageHeader title="Bộ sưu tập"><Link className="button subtle" to={paths.home}><ScanLine size={18} /> Mở Studio</Link></PageHeader>
    <form className="surface filters" onSubmit={event => { event.preventDefault(); setFilters(form); setPage(1); }}>
      <Field label="Tìm theo tên hoặc SKU"><input value={form.search} maxLength={120} onChange={event => set('search', event.target.value)} /></Field>
      <FilterSelect label="Danh mục" value={form.categorySlug} onChange={value => set('categorySlug', value)} options={categoryOptions} />
      <FilterSelect label="Kích thước" value={form.size} onChange={value => set('size', value)}
        options={Object.fromEntries(['XS', 'S', 'M', 'L', 'XL', 'XXL', 'FreeSize', ...Array.from({ length: 10 }, (_, index) => 36 + index)].map(size => [size, size]))} />
      <Field label="Giá từ"><input type="number" min="0" value={form.minPrice} onChange={event => set('minPrice', event.target.value)} /></Field>
      <Field label="Giá đến"><input type="number" min={form.minPrice || 0} value={form.maxPrice} onChange={event => set('maxPrice', event.target.value)} /></Field>
      <FilterSelect label="Sắp xếp" value={form.sort} onChange={value => set('sort', value)}
        empty="Mặc định" options={{ 'price-asc': 'Giá tăng dần', 'price-desc': 'Giá giảm dần', name: 'Theo tên' }} />
      <label className="check"><input type="checkbox" checked={form.inStockOnly} onChange={event => set('inStockOnly', event.target.checked)} /> Còn hàng</label>
      <button className="button primary">Áp dụng</button>
    </form>
    <RequestState result={products}>
      {products.data?.items.length ? <div className="product-grid">{products.data.items.map(product => {
        const available = product.variantSkus.filter(sku => sku.availableQty > 0 && (!filters.size || sku.size === filters.size));
        const first = available[0];
        const quantity = available.reduce((total, sku) => total + sku.availableQty, 0);
        return <article className="product-card" key={product.id}>
          <Link className="product-photo" to={productPath(product.slug)}><img loading="lazy" src={imageUrl(product.thumbnailUrl)} alt={product.name} /></Link>
          <div className="product-card-copy">
            <Link to={productPath(product.slug)}><h2>{product.name}</h2></Link>
            <strong className="mono">{money(product.basePrice)}</strong>
            <div className="card-stock"><span>{quantity ? 'Còn ' + quantity + ' sản phẩm' : 'Hết hàng'}</span>
              <span className="swatches">{product.colors.map(color => <span key={color.name} style={{ '--swatch': color.hex }} title={color.name} />)}</span></div>
            <div className="button-row">
              <button className="button subtle" disabled={!first} onClick={() => addProduct(product, first)} title={first && first.size + ' · ' + first.colorName}>
                <ShoppingBag size={17} /> Thêm nhanh
              </button>
              {product.tryOnEnabled && <Link to={paths.tryOn + '?product=' + encodeURIComponent(product.slug)} className="icon-button" aria-label={'Thử ' + product.name}><ScanLine size={20} /></Link>}
            </div>
          </div>
        </article>;
      })}</div> : <p className="surface empty">Không tìm thấy sản phẩm phù hợp.</p>}
      <Pagination result={products.data} onChange={setPage} />
    </RequestState>
  </main>;
}
