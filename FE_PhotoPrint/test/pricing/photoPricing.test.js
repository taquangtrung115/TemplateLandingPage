import { expect, it } from 'vitest';
import { calculatePhotoPrintPrice, comboDiscountFor } from '../../src/utils/photoPricing';

it('rounds the line total from raw unit precision', () => {
  const price = calculatePhotoPrintPrice({
    pricingMode: 'PerPrintSizeTier', basePrice: 2000, sizePrice: 1005, quantity: 3,
    discountTiers: [{ minQty: 3, discountPercent: 10 }],
  });
  expect(price).toMatchObject({ unitFinalPrice: 905, lineTotal: 2714, discountTotal: 302 });
});

it('applies the combo discount only to three distinct eligible standard services in the same group', () => {
  const products = ['anh-the', 'in-anh-10x15', 'anh-polaroid'].map(productSlug => ({
    productSlug, comboGroupId: 'combo-1', turnaroundMode: 'Standard', lineTotal: 10001,
  }));
  expect(comboDiscountFor(products)).toBe(4500);
  expect(comboDiscountFor([products[0], products[0], products[2]])).toBe(0);
  expect(comboDiscountFor([products[0], products[1], { ...products[2], turnaroundMode: 'Rush' }])).toBe(0);
  expect(comboDiscountFor([products[0], products[1], { ...products[2], comboGroupId: 'combo-2' }])).toBe(0);
});
