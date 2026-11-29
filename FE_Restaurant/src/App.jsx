import React, { useEffect } from 'react';
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import PublicPage from './pages/public/PublicPage.jsx';
import AdminLayout from './pages/admin/AdminLayout.jsx';
import CatalogPage from './pages/admin/CatalogPage.jsx';
import ReservationsPage from './pages/admin/ReservationsPage.jsx';
import FloorPage from './pages/admin/FloorPage.jsx';
import InventoryPage from './pages/admin/InventoryPage.jsx';
import SalesPage from './pages/admin/SalesPage.jsx';
import { routes } from './utils/routes.js';
import { notifyPortalNavigation, workspaceBase } from './utils/workspace.js';

function NavigationReporter() {
  const { pathname, search } = useLocation();
  useEffect(() => { notifyPortalNavigation(); }, [pathname, search]);
  return null;
}

export default function App() {
  return <BrowserRouter basename={workspaceBase()}>
    <NavigationReporter />
    <Routes>
      <Route path={routes.home} element={<PublicPage />} />
      <Route element={<AdminLayout />}>
        <Route path={routes.admin} element={<ReservationsPage />} />
        <Route path={routes.floor} element={<FloorPage />} />
        <Route path={routes.catalogs} element={<CatalogPage />} />
        <Route path={routes.stock} element={<InventoryPage />} />
        <Route path={routes.sales} element={<SalesPage />} />
      </Route>
      <Route path="*" element={<Navigate to={routes.home} replace />} />
    </Routes>
  </BrowserRouter>;
}
