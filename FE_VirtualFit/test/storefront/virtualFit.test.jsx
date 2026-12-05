import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import ProductSelection from '../../src/components/ProductSelection';
import HomeTryOnPage from '../../src/pages/HomeTryOnPage';
import { catalogApi } from '../../src/api/virtualFitApi';
import { cartLines, inspectCart } from '../../src/contexts/CartContext';
import { assertCurrentScope, scopeRequest } from '../../src/utils/tenantScope';
import { vietQrPayload } from '../../src/utils/vietQr';

afterEach(() => {
  cleanup();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
  history.replaceState({}, '', '/');
});

describe('VirtualFit storefront', () => {
  it('renders the initial studio while the catalog request is pending', () => {
    vi.stubGlobal('matchMedia', () => ({ matches: false }));
    vi.spyOn(catalogApi, 'categories').mockImplementation(() => new Promise(() => {}));
    render(<MemoryRouter><HomeTryOnPage /></MemoryRouter>);
    expect(screen.getByRole('main', { name: 'VirtualFit Spatial Try-On Studio' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Đang tải');
  });

  it('binds the active size and color to the correct stock and SKU', () => {
    const product = { variantSkus: [
      { id: '2', skuCode: 'VF-WHT-M', size: 'M', colorName: 'Trắng', colorHex: '#ffffff', availableQty: 4, isActive: true },
      { id: '1', skuCode: 'VF-CHR-L', size: 'L', colorName: 'Than', colorHex: '#222222', availableQty: 0, isActive: true },
    ] };
    render(<ProductSelection product={product}>{sku => <button disabled={!sku?.availableQty}>Thêm vào giỏ</button>}</ProductSelection>);
    expect(screen.getByText('Còn 4 sản phẩm')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Thêm vào giỏ' })).toBeEnabled();
    fireEvent.click(screen.getByRole('button', { name: 'L', exact: true }));
    expect(screen.getByRole('button', { name: 'Than' })).toHaveAttribute('aria-pressed', 'true');
    expect(screen.getByText('VF-CHR-L')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Thêm vào giỏ' })).toBeDisabled();
  });

  it('keeps quantities for review when availability or price changes', () => {
    const items = [{ id: 'b', quantity: 2, unitPrice: 100 }, { id: 'a', quantity: 1, unitPrice: 100 }];
    expect(cartLines(items)).toEqual([{ variantSkuId: 'a', quantity: 1 }, { variantSkuId: 'b', quantity: 2 }]);
    const result = inspectCart(items, [{ id: 'b', availableQty: 1, unitPrice: 120 }]);
    expect(result.priceChanged).toBe(true);
    expect(result.refreshed.map(row => [row.quantity, row.availableQty])).toEqual([[2, 1], [1, 0]]);
    expect(result.unavailable).toHaveLength(2);
  });

  it('accepts the exact available quantity at an unchanged price without mutating the cart', () => {
    const rows = [{ id: 'sku-l', quantity: 2, unitPrice: 40000, availableQty: 5 }];
    const result = inspectCart(rows, [{ id: 'sku-l', availableQty: 2, unitPrice: 40000 }]);
    expect(result.unavailable).toEqual([]);
    expect(result.priceChanged).toBe(false);
    expect(result.refreshed[0]).toMatchObject({ quantity: 2, availableQty: 2 });
    expect(rows[0].availableQty).toBe(5);
  });

  it('keeps API calls in the tenant and rejects a stale response', () => {
    history.replaceState({}, '', '/t/tenant-one/shop');
    const config = scopeRequest({ url: '/products' });
    expect(config.baseURL).toBe('/t/tenant-one/api/v1/virtualfit');
    expect(scopeRequest({ url: '/auth/login' }).baseURL).toBe('/api/v1');
    expect(() => scopeRequest({ url: '//example.test' })).toThrow();
    history.replaceState({}, '', '/t/tenant-two/shop');
    expect(() => assertCurrentScope({ config })).toThrow('Workspace đã thay đổi');
  });

  it('builds a VietQR with the exact payment amount and memo', () => {
    const config = { bankEnabled: true, bankCode: 'MB', bankAccountNumber: '0123456789', bankAccountName: 'Test Account' };
    const memo = 'VF-20261128-AB123456 BANK';
    const payload = vietQrPayload(config, 1090000, memo);
    expect(payload).toContain('970422');
    expect(payload).toContain('54071090000');
    expect(payload).toContain(memo);
    expect(payload).toMatch(/6304[0-9A-F]{4}$/);
    expect(vietQrPayload(config, 1090000.5, memo)).toBe('');
    expect(vietQrPayload({ ...config, bankEnabled: false }, 1090000, memo)).toBe('');
  });
});
