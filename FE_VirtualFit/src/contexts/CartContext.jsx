import { createContext, useContext, useEffect, useMemo, useState } from 'react';
import { workspaceKey } from '../utils/tenantScope';
import { orderApi } from '../api/virtualFitApi';

const CartContext = createContext(null);

function storageKey() { return 'virtualfit_cart:' + workspaceKey(); }
function loadCart() {
  try {
    const value = JSON.parse(localStorage.getItem(storageKey()) || '[]');
    return Array.isArray(value) ? value.filter(row => row?.id && Number.isInteger(row.quantity) && row.quantity > 0).slice(0, 50) : [];
  } catch { return []; }
}

export function cartLines(items) {
  return items.map(row => ({ variantSkuId: row.id, quantity: row.quantity })).sort((left, right) => left.variantSkuId.localeCompare(right.variantSkuId));
}

export function inspectCart(rows, inventory) {
  const stock = new Map(inventory.map(item => [item.id, item]));
  const refreshed = rows.map(row => ({ ...row, ...(stock.get(row.id) || { availableQty: 0 }) }));
  const unavailable = refreshed.filter(row => row.quantity > row.availableQty);
  const priceChanged = refreshed.some((row, index) => row.unitPrice !== rows[index].unitPrice);
  return { refreshed, unavailable, priceChanged };
}

export function CartProvider({ children }) {
  const [items, setItems] = useState(loadCart);
  const [open, setOpen] = useState(false);

  useEffect(() => {
    try { localStorage.setItem(storageKey(), JSON.stringify(items)); } catch { /* The live cart remains usable. */ }
  }, [items]);

  function addProduct(product, sku, reveal = true) {
    if (!sku?.availableQty) return;
    setItems(current => {
      const previous = current.find(row => row.id === sku.id);
      const quantity = Math.min(99, sku.availableQty, (previous?.quantity ?? 0) + 1);
      const row = { id: sku.id, productId: product.id, productName: product.name, slug: product.slug, skuCode: sku.skuCode,
        size: sku.size, colorName: sku.colorName, thumbnailUrl: product.thumbnailUrl, unitPrice: product.basePrice,
        availableQty: sku.availableQty, quantity };
      if (previous) return current.map(item => item.id === sku.id ? row : item);
      return current.length >= 50 ? current : [...current, row];
    });
    if (reveal) setOpen(true);
  }

  function change(id, value) {
    setItems(current => value <= 0 ? current.filter(row => row.id !== id) : current.map(row => row.id === id
      ? { ...row, quantity: Math.max(1, Math.min(value, 99, row.availableQty)) } : row));
  }

  async function validate(rows) {
    const result = inspectCart(rows, await orderApi.validateCart(cartLines(rows)));
    setItems(current => current === rows ? result.refreshed : current);
    return result;
  }

  const subtotal = useMemo(() => items.reduce((total, item) => total + item.unitPrice * item.quantity, 0), [items]);
  return <CartContext.Provider value={{ items, open, setOpen, subtotal, addProduct, change, validate, clear: () => setItems([]) }}>{children}</CartContext.Provider>;
}

export const useCart = () => useContext(CartContext);
