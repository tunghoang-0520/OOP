import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'sonner';
import { AuthProvider } from './context/AuthContext';
import { AlertStreamProvider } from './context/AlertStreamContext';
import { RoleRouteGuard } from './features/auth/RoleRouteGuard';
import { LoginPage } from './features/auth/LoginPage';
import { ChangePasswordPage } from './features/auth/ChangePasswordPage';
import { MainShellLayout } from './features/layout/MainShellLayout';
import { DashboardPage } from './features/dashboard/DashboardPage';
import { DrugCatalogPage } from './features/inventory/DrugCatalogPage';
import { SupplierCatalogPage } from './features/inventory/SupplierCatalogPage';
import { ImportReceiptPage } from './features/inventory/ImportReceiptPage';
import { DrugBatchManagementPage } from './features/inventory/DrugBatchManagementPage';
import { StockDisposalPage } from './features/inventory/StockDisposalPage';
import { SupplierDebtPaymentPage } from './features/inventory/SupplierDebtPaymentPage';
import { StockExpiryReportPage } from './features/inventory/StockExpiryReportPage';
import { ProcurementDebtReportPage } from './features/inventory/ProcurementDebtReportPage';
import { UserManagementPage } from './features/sales/UserManagementPage';
import { CustomerCatalogPage } from './features/sales/CustomerCatalogPage';
import { PromotionCatalogPage } from './features/sales/PromotionCatalogPage';
import { PosCheckoutPage } from './features/sales/PosCheckoutPage';
import { ReturnExchangePage } from './features/sales/ReturnExchangePage';
import { InvoiceManagementPage } from './features/sales/InvoiceManagementPage';
import { RevenueReportPage } from './features/sales/RevenueReportPage';
import { PrescriptionReportPage } from './features/sales/PrescriptionReportPage';
import { ProfitSummaryReportPage } from './features/sales/ProfitSummaryReportPage';
import { PermissionManagementPage } from './features/system/PermissionManagementPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <AlertStreamProvider>
          <BrowserRouter>
            <Routes>
              <Route path="/login" element={<LoginPage />} />

              <Route
                path="/"
                element={
                  <RoleRouteGuard>
                    <MainShellLayout />
                  </RoleRouteGuard>
                }
              >
                <Route index element={<DashboardPage />} />

                {/* 1. Quản trị hệ thống */}
                <Route
                  path="users"
                  element={
                    <RoleRouteGuard featureKey="users" allowedRoles={['QuanTriVien']}>
                      <UserManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="permissions"
                  element={
                    <RoleRouteGuard featureKey="permissions" allowedRoles={['QuanTriVien']}>
                      <PermissionManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="change-password"
                  element={
                    <RoleRouteGuard>
                      <ChangePasswordPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 2. Danh mục */}
                <Route
                  path="drugs"
                  element={
                    <RoleRouteGuard featureKey="drugs" allowedRoles={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <DrugCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="suppliers"
                  element={
                    <RoleRouteGuard featureKey="suppliers" allowedRoles={['QuanTriVien', 'ThuKho']}>
                      <SupplierCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="customers"
                  element={
                    <RoleRouteGuard featureKey="customers" allowedRoles={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <CustomerCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="promotions"
                  element={
                    <RoleRouteGuard featureKey="promotions" allowedRoles={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <PromotionCatalogPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 3. Kho thuốc (TV1) */}
                <Route
                  path="imports"
                  element={
                    <RoleRouteGuard featureKey="imports" allowedRoles={['QuanTriVien', 'ThuKho']}>
                      <ImportReceiptPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="batches"
                  element={
                    <RoleRouteGuard featureKey="batches" allowedRoles={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <DrugBatchManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="disposals"
                  element={
                    <RoleRouteGuard featureKey="disposals" allowedRoles={['QuanTriVien', 'ThuKho']}>
                      <StockDisposalPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="debt-payments"
                  element={
                    <RoleRouteGuard featureKey="debt-payments" allowedRoles={['QuanTriVien', 'ThuKho']}>
                      <SupplierDebtPaymentPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 4. Bán thuốc (TV2) */}
                <Route
                  path="pos"
                  element={
                    <RoleRouteGuard featureKey="pos" allowedRoles={['QuanTriVien', 'DuocSi']}>
                      <PosCheckoutPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="invoices"
                  element={
                    <RoleRouteGuard featureKey="invoices" allowedRoles={['QuanTriVien', 'DuocSi']}>
                      <InvoiceManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="returns"
                  element={
                    <RoleRouteGuard featureKey="returns" allowedRoles={['QuanTriVien', 'DuocSi']}>
                      <ReturnExchangePage />
                    </RoleRouteGuard>
                  }
                />

                {/* 5. Báo cáo Kho (BC01–BC02) */}
                <Route
                  path="reports/inventory"
                  element={
                    <RoleRouteGuard featureKey="reports-inventory" allowedRoles={['QuanTriVien', 'ThuKho']}>
                      <StockExpiryReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/procurement"
                  element={
                    <RoleRouteGuard featureKey="reports-procurement" allowedRoles={['QuanTriVien', 'ThuKho']}>
                      <ProcurementDebtReportPage />
                    </RoleRouteGuard>
                  }
                />
                {/* 6. Báo cáo Doanh Thu (BC03–BC05) */}
                <Route
                  path="reports/revenue"
                  element={
                    <RoleRouteGuard featureKey="reports-revenue" allowedRoles={['QuanTriVien', 'DuocSi']}>
                      <RevenueReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/prescriptions"
                  element={
                    <RoleRouteGuard featureKey="reports-prescriptions" allowedRoles={['QuanTriVien', 'DuocSi']}>
                      <PrescriptionReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route path="reports/customers" element={<Navigate to="/reports/prescriptions" replace />} />
                <Route
                  path="reports/profit"
                  element={
                    <RoleRouteGuard featureKey="reports-profit" allowedRoles={['QuanTriVien']}>
                      <ProfitSummaryReportPage />
                    </RoleRouteGuard>
                  }
                />

                <Route path="*" element={<Navigate to="/" replace />} />
              </Route>
            </Routes>
          </BrowserRouter>
          <Toaster position="top-right" richColors closeButton />
        </AlertStreamProvider>
      </AuthProvider>
    </QueryClientProvider>
  );
}

export default App;
