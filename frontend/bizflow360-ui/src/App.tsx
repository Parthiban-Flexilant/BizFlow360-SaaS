import React, { Suspense, lazy } from 'react';
import { HashRouter, Routes, Route, Navigate } from 'react-router-dom';
import { ThemeProvider } from './context/ThemeContext';
import { ToastProvider } from './context/ToastContext';
import { AuthProvider } from './context/AuthContext';
import { ProtectedRoute } from './components/auth/ProtectedRoute';
import { AppLayout } from './layout/AppLayout';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { DashboardPage } from './pages/DashboardPage';

const CustomersPage = lazy(() => import('./pages/CustomersPage').then((m) => ({ default: m.CustomersPage })));
const GarageJobCardsPage = lazy(() => import('./pages/GarageJobCardsPage').then((m) => ({ default: m.GarageJobCardsPage })));
const GarageJobCardDetailPage = lazy(() => import('./pages/GarageJobCardDetailPage').then((m) => ({ default: m.GarageJobCardDetailPage })));

const TuitionStudentsPage = lazy(() => import('./pages/tuition/TuitionStudentsPage'));
const TuitionStudentDetailPage = lazy(() => import('./pages/tuition/TuitionStudentDetailPage'));
const TuitionGuardiansPage = lazy(() => import('./pages/tuition/TuitionGuardiansPage'));
const TuitionCoursesPage = lazy(() => import('./pages/tuition/TuitionCoursesPage'));
const TuitionTeachersPage = lazy(() => import('./pages/tuition/TuitionTeachersPage'));
const TuitionBatchesPage = lazy(() => import('./pages/tuition/TuitionBatchesPage'));
const TuitionEnrollmentsPage = lazy(() => import('./pages/tuition/TuitionEnrollmentsPage'));
const TuitionAttendancePage = lazy(() => import('./pages/tuition/TuitionAttendancePage'));
const TuitionFeesInvoicesPage = lazy(() => import('./pages/tuition/TuitionFeesInvoicesPage'));
const TuitionPaymentsPage = lazy(() => import('./pages/tuition/TuitionPaymentsPage'));
const TuitionExamsPage = lazy(() => import('./pages/tuition/TuitionExamsPage'));
const TuitionDashboardReportsPage = lazy(() => import('./pages/tuition/TuitionDashboardReportsPage'));
const TuitionNoticesPage = lazy(() => import('./pages/tuition/TuitionNoticesPage'));
const TuitionInstituteProfilePage = lazy(() => import('./pages/tuition/TuitionInstituteProfilePage'));
const TuitionMastersPage = lazy(() => import('./pages/tuition/TuitionMastersPage'));
const ComponentShowcasePage = lazy(() => import('./pages/ComponentShowcasePage').then((m) => ({ default: m.ComponentShowcasePage })));
const SettingsPage = lazy(() => import('./pages/SettingsPage').then((m) => ({ default: m.SettingsPage })));
import { NotFoundPage } from './pages/NotFoundPage';

const OrganizationsPage = lazy(() => import('./pages/OrganizationsPage'));
const BranchesPage = lazy(() => import('./pages/BranchesPage'));
const SaasAdminPage = lazy(() => import('./pages/SaasAdminPage'));
const InventoryPage = lazy(() => import('./pages/InventoryPage'));
const PurchasePage = lazy(() => import('./pages/PurchasePage'));
const SalesPosPage = lazy(() => import('./pages/SalesPosPage'));
const CrmPage = lazy(() => import('./pages/CrmPage'));
const AppointmentsPage = lazy(() => import('./pages/AppointmentsPage'));
const AccountingPage = lazy(() => import('./pages/AccountingPage'));
const HrPayrollPage = lazy(() => import('./pages/HrPayrollPage'));
const ProjectsPage = lazy(() => import('./pages/ProjectsPage'));
const DocumentsPage = lazy(() => import('./pages/DocumentsPage'));
const ReportsPage = lazy(() => import('./pages/ReportsPage'));
const GarageWorkshopPage = lazy(() => import('./pages/GarageWorkshopPage'));
const OperationsProHubPage = lazy(() => import('./pages/OperationsProHubPage'));

export const App: React.FC = () => {
  return (
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <HashRouter>
            <Suspense fallback={<div className="p-8 text-center text-sm text-slate-500">Loading...</div>}>
              <Routes>
              {/* Public Authentication Routes */}
              <Route path="/login" element={<LoginPage />} />
              <Route path="/register" element={<RegisterPage />} />

              {/* Protected Application Layout & Child Routes */}
              <Route element={<ProtectedRoute />}>
                <Route path="/" element={<AppLayout />}>
                  <Route index element={<DashboardPage />} />
                  <Route path="organizations" element={<OrganizationsPage />} />
                  <Route path="branches" element={<BranchesPage />} />
                  <Route path="workspace-admin" element={<SaasAdminPage />} />
                  <Route path="inventory" element={<InventoryPage />} />
                  <Route path="purchase" element={<PurchasePage />} />
                  <Route path="sales" element={<SalesPosPage />} />
                  <Route path="crm" element={<CrmPage />} />
                  <Route path="appointments" element={<AppointmentsPage />} />
                  <Route path="accounting" element={<AccountingPage />} />
                  <Route path="hr" element={<HrPayrollPage />} />
                  <Route path="projects" element={<ProjectsPage />} />
                  <Route path="documents" element={<DocumentsPage />} />
                  <Route path="reports" element={<ReportsPage />} />
                  <Route path="operations-pro" element={<OperationsProHubPage />} />
                  <Route path="customers" element={<CustomersPage />} />
                  <Route path="garage" element={<GarageJobCardsPage />} />
                  <Route path="garage/workshop" element={<GarageWorkshopPage />} />
                  <Route path="garage/job-cards/:id" element={<GarageJobCardDetailPage />} />
                  <Route path="tuition" element={<TuitionDashboardReportsPage />} />
                  <Route path="tuition/reports" element={<TuitionDashboardReportsPage />} />
                  <Route path="tuition/students" element={<TuitionStudentsPage />} />
                  <Route path="tuition/students/:id" element={<TuitionStudentDetailPage />} />
                  <Route path="tuition/guardians" element={<TuitionGuardiansPage />} />
                  <Route path="tuition/courses" element={<TuitionCoursesPage />} />
                  <Route path="tuition/subjects" element={<TuitionMastersPage defaultMaster="subjects" title="Subjects" />} />
                  <Route path="tuition/teachers" element={<TuitionTeachersPage />} />
                  <Route path="tuition/batches" element={<TuitionBatchesPage />} />
                  <Route path="tuition/enrollments" element={<TuitionEnrollmentsPage />} />
                  <Route path="tuition/attendance" element={<TuitionAttendancePage />} />
                  <Route path="tuition/fees" element={<TuitionFeesInvoicesPage />} />
                  <Route path="tuition/payments" element={<TuitionPaymentsPage />} />
                  <Route path="tuition/exams" element={<TuitionExamsPage />} />
                  <Route path="tuition/notices" element={<TuitionNoticesPage />} />
                  <Route path="tuition/institute-profile" element={<TuitionInstituteProfilePage />} />
                  <Route path="tuition/masters" element={<TuitionMastersPage />} />
                  {import.meta.env.DEV && (
                    <Route path="components" element={<ComponentShowcasePage />} />
                  )}
                  <Route path="security" element={<SettingsPage />} />
                  <Route path="settings" element={<SettingsPage />} />
                  <Route path="profile" element={<SettingsPage />} />
                  <Route path="404" element={<NotFoundPage />} />
                  <Route path="*" element={<Navigate to="/404" replace />} />
                </Route>
              </Route>
            </Routes>
            </Suspense>
          </HashRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

export default App;
