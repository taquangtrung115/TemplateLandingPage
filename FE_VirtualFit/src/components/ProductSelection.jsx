import { useState } from 'react';

const sizeOrder = ['XS', 'S', 'M', 'L', 'XL', 'XXL'];
const sortSizes = (left, right) => sizeOrder.includes(left) && sizeOrder.includes(right)
  ? sizeOrder.indexOf(left) - sizeOrder.indexOf(right) : left.localeCompare(right, 'vi', { numeric: true });

export default function ProductSelection({ product, children }) {
  const skus = product.variantSkus?.filter(sku => sku.isActive) ?? [];
  const initial = skus.find(sku => sku.size === 'M' && sku.availableQty > 0) || skus.find(sku => sku.availableQty > 0) || skus[0];
  const [option, setOption] = useState({ size: initial?.size, color: initial?.colorName });
  const sizes = [...new Set(skus.map(sku => sku.size))].sort(sortSizes);
  const colors = [...new Map(skus.map(sku => [sku.colorName, sku.colorHex])).entries()];
  const sku = skus.find(sku => sku.size === option.size && sku.colorName === option.color);
  return <div className="product-selection">
    {sizes.length > 0 && <div className="variant-row" aria-label="Kích thước">
      <span>Size</span>{sizes.map(size => <button type="button" key={size} className="size-chip" aria-pressed={option.size === size}
        onClick={() => {
          const current = skus.find(row => row.size === size && row.colorName === option.color);
          const next = current || skus.find(row => row.size === size && row.availableQty > 0) || skus.find(row => row.size === size);
          setOption({ size, color: next.colorName });
        }}>{size === 'FreeSize' ? 'Free size' : size}</button>)}
    </div>}
    {colors.length > 0 && <div className="variant-row" aria-label="Màu sắc">
      <span key={option.color} className="color-label">Màu · {option.color}</span>
      {colors.map(([name, hex]) => <button type="button" key={name} className="color-dot" style={{ '--swatch': hex }} title={name}
        aria-label={name} aria-pressed={option.color === name} onClick={() => {
          const current = skus.find(row => row.size === option.size && row.colorName === name);
          const next = current || skus.find(row => row.colorName === name && row.availableQty > 0) || skus.find(row => row.colorName === name);
          setOption({ size: next.size, color: name });
        }} />)}
    </div>}
    <div className="stock-caption" aria-live="polite">{sku?.availableQty ? 'Còn ' + sku.availableQty + ' sản phẩm' : 'Hết hàng'}{sku && <span>{sku.skuCode}</span>}</div>
    {children(sku)}
  </div>;
}
