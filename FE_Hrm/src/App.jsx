import { useEffect } from 'react';
import { BrowserRouter, Link, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { AuthProvider } from './contexts/AuthContext';
import { workspaceBasename } from './utils/tenantScope';
import { notifyPortalNavigation } from './utils/portalNavigation';
import { paths } from './routes';
import WorkspaceGate from './components/WorkspaceGate';
import Shell from './components/Shell';
import { LoginPage } from './pages/EntryPages';
import DashboardPage from './pages/admin/DashboardPage';
import { EmployeesPage, EmployeeDetailPage } from './pages/admin/EmployeesPages';
import ContractsPage from './pages/admin/ContractsPage';
import { AppraisalsPage, RecruitmentPage } from './pages/admin/TalentPages';
import TimelinePage from './pages/TimelinePage';
import AttendancePage from './pages/admin/AttendancePage';
import { CatalogsPage, InsurancePage, RequestsAdminPage } from './pages/admin/OperationsPages';
import PayrollPage from './pages/admin/PayrollPage';
import { CheckInPage, SelfHomePage, SelfPayslipsPage, SelfRequestsPage, SelfReviewPage, SelfSchedulePage } from './pages/me/SelfPages';
import CareersPage from './pages/CareersPage';

function NavigationSync() {
  const { pathname, search, hash } = useLocation();
  useEffect(() => {
    notifyPortalNavigation(workspaceBasename() + pathname + search + hash);
  }, [pathname, search, hash]);
  return null;
}

export default function App() {
  const base = workspaceBasename();
  return <BrowserRouter basename={base}><AuthProvider key={base}><NavigationSync /><Routes>
    <Route path={paths.login} element={<LoginPage />} />
    <Route path={paths.careers} element={<CareersPage />} />
    <Route path={paths.careers + '/:slug'} element={<CareersPage />} />
    <Route path="/" element={<Navigate replace to={base ? paths.me : paths.login} />} />
    <Route element={<WorkspaceGate admin />}><Route element={<Shell admin />}>
      <Route path={paths.admin} element={<DashboardPage />} />
      <Route path={paths.employees} element={<EmployeesPage />} />
      <Route path={paths.employees + '/:id'} element={<EmployeeDetailPage />} />
      <Route path={paths.contracts} element={<ContractsPage />} />
      <Route path={paths.recruitment} element={<RecruitmentPage />} />
      <Route path={paths.appraisals} element={<AppraisalsPage />} />
      <Route path={paths.timeline} element={<TimelinePage />} />
      <Route path={paths.attendance} element={<AttendancePage />} />
      <Route path={paths.leaves} element={<RequestsAdminPage mode="leaves" />} />
      <Route path={paths.trips} element={<RequestsAdminPage mode="trips" />} />
      <Route path={paths.payroll} element={<PayrollPage />} />
      <Route path={paths.welfare} element={<RequestsAdminPage mode="welfare" />} />
      <Route path={paths.insurance} element={<InsurancePage />} />
      <Route path={paths.catalogs} element={<CatalogsPage />} />
    </Route></Route>
    <Route element={<WorkspaceGate />}><Route element={<Shell />}>
      <Route path={paths.me} element={<SelfHomePage />} />
      <Route path={paths.checkIn} element={<CheckInPage />} />
      <Route path={paths.schedule} element={<SelfSchedulePage />} />
      <Route path={paths.requests} element={<SelfRequestsPage />} />
      <Route path={paths.payslips} element={<SelfPayslipsPage />} />
      <Route path={paths.assessment} element={<SelfReviewPage />} />
    </Route></Route>
    <Route path="*" element={<main className="entry"><section className="panel entry-card"><h1>Không tìm thấy trang</h1><Link to="/">Về trang chính</Link></section></main>} />
  </Routes></AuthProvider></BrowserRouter>;
}
