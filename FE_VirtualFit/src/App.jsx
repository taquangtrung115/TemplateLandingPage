import { lazy, Suspense, useEffect } from 'react';
import { Link, Route, Routes, useLocation } from 'react-router-dom';
import { AuthProvider } from './contexts/AuthContext';
import { CartProvider } from './contexts/CartContext';
import StorefrontLayout from './layouts/StorefrontLayout';
import AdminLayout from './layouts/AdminLayout';
import WorkspaceGate from './components/WorkspaceGate';
import HomeTryOnPage from './pages/HomeTryOnPage';
import { notifyPortalNavigation } from './utils/portalNavigation';
import { paths } from './routes/paths';

const CatalogPage = lazy(() => import('./pages/CatalogPage'));
const ProductDetailPage = lazy(() => import('./pages/ProductDetailPage'));
const CartPage = lazy(() => import('./pages/CartPage'));
const CheckoutPage = lazy(() => import('./pages/CheckoutPage'));
const OrderTrackingPage = lazy(() => import('./pages/OrderTrackingPage'));
const BillDetailPage = lazy(() => import('./pages/BillDetailPage'));
const LoginPage = lazy(() => import('./pages/LoginPage'));
const AdminDashboardPage = lazy(() => import('./pages/admin/AdminDashboardPage'));
const AdminCatalogPage = lazy(() => import('./pages/admin/AdminCatalogPage'));
const AdminInventoryPage = lazy(() => import('./pages/admin/AdminInventoryPage'));
const AdminOrdersPage = lazy(() => import('./pages/admin/AdminOrdersPage'));
const AdminBillsPage = lazy(() => import('./pages/admin/AdminBillsPage'));
const AdminPaymentsPage = lazy(() => import('./pages/admin/AdminPaymentsPage'));

export default function App() {
  const location = useLocation();
  useEffect(() => {
    notifyPortalNavigation();
    if (!location.hash) window.scrollTo({ top: 0, behavior: 'instant' });
  }, [location.pathname, location.search, location.hash]);

  return <AuthProvider><CartProvider><Suspense fallback={<p className="page loading" role="status">Đang mở trang</p>}><Routes>
    <Route element={<StorefrontLayout />}>
      <Route path={paths.home} element={<HomeTryOnPage />} />
      <Route path={paths.tryOn} element={<HomeTryOnPage />} />
      <Route path={paths.shop} element={<CatalogPage />} />
      <Route path={paths.products + '/:slug'} element={<ProductDetailPage />} />
      <Route path={paths.cart} element={<CartPage />} />
      <Route path={paths.checkout} element={<CheckoutPage />} />
      <Route path={paths.track} element={<OrderTrackingPage />} />
      <Route path={paths.bills} element={<BillDetailPage />} />
      <Route path={paths.bills + '/:billNumber'} element={<BillDetailPage />} />
      <Route path={paths.login} element={<LoginPage />} />
      <Route path="*" element={<main className="page"><h1>Không tìm thấy trang</h1><Link to={paths.home}>Về Studio</Link></main>} />
    </Route>
    <Route element={<WorkspaceGate />}><Route element={<AdminLayout />}>
      <Route path={paths.admin} element={<AdminDashboardPage />} />
      <Route path={paths.adminCatalog} element={<AdminCatalogPage />} />
      <Route path={paths.adminInventory} element={<AdminInventoryPage />} />
      <Route path={paths.adminOrders} element={<AdminOrdersPage />} />
      <Route path={paths.adminBills} element={<AdminBillsPage />} />
      <Route path={paths.adminPayments} element={<AdminPaymentsPage />} />
    </Route></Route>
  </Routes></Suspense></CartProvider></AuthProvider>;
}
