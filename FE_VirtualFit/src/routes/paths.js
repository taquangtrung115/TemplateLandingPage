export const paths = {
  home: '/', tryOn: '/try-on', shop: '/shop', products: '/products', cart: '/cart', checkout: '/checkout',
  track: '/orders/track', bills: '/bills', login: '/login', admin: '/admin',
  adminCatalog: '/admin/catalog', adminInventory: '/admin/inventory', adminOrders: '/admin/orders',
  adminBills: '/admin/bills', adminPayments: '/admin/payments',
};

export const productPath = slug => paths.products + '/' + encodeURIComponent(slug);
export const billPath = number => paths.bills + '/' + encodeURIComponent(number);
export const trackingPath = code => paths.track + '?orderCode=' + encodeURIComponent(code);
