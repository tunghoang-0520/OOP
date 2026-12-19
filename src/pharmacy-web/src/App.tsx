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
import { ShiftManagementPage } from './features/sales/ShiftManagementPage';
import { InvoiceManagementPage } from './features/sales/InvoiceManagementPage';
import { RevenueReportPage } from './features/sales/RevenueReportPage';
import { PrescriptionReportPage } from './features/sales/PrescriptionReportPage';
import { ProfitSummaryReportPage } from './features/sales/ProfitSummaryReportPage';
import { ConfigurationManagementPage } from './features/system/ConfigurationManagementPage';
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
                    <RoleRouteGuard featureKey="users" allowedRoles={['Admin']}>
                      <UserManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="permissions"
                  element={
                    <RoleRouteGuard featureKey="permissions" allowedRoles={['Admin']}>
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
                <Route
                  path="settings"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <ConfigurationManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="vietqr-settings"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <ConfigurationManagementPage defaultTab="vietqr" />
                    </RoleRouteGuard>
                  }
                />

                {/* 2. Danh mục */}
                <Route
                  path="drugs"
                  element={
                    <RoleRouteGuard featureKey="drugs" allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <DrugCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="suppliers"
                  element={
                    <RoleRouteGuard featureKey="suppliers" allowedRoles={['Admin', 'WarehouseManager']}>
                      <SupplierCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="customers"
                  element={
                    <RoleRouteGuard featureKey="customers" allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <CustomerCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="promotions"
                  element={
                    <RoleRouteGuard featureKey="promotions" allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <PromotionCatalogPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 3. Kho thuốc (TV1) */}
                <Route
                  path="imports"
                  element={
                    <RoleRouteGuard featureKey="imports" allowedRoles={['Admin', 'WarehouseManager']}>
                      <ImportReceiptPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="batches"
                  element={
                    <RoleRouteGuard featureKey="batches" allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <DrugBatchManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="disposals"
                  element={
                    <RoleRouteGuard featureKey="disposals" allowedRoles={['Admin', 'WarehouseManager']}>
                      <StockDisposalPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="debt-payments"
                  element={
                    <RoleRouteGuard featureKey="debt-payments" allowedRoles={['Admin', 'WarehouseManager']}>
                      <SupplierDebtPaymentPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 4. Bán thuốc (TV2) */}
                <Route
                  path="pos"
                  element={
                    <RoleRouteGuard featureKey="pos" allowedRoles={['Admin', 'Pharmacist']}>
                      <PosCheckoutPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="invoices"
                  element={
                    <RoleRouteGuard featureKey="invoices" allowedRoles={['Admin', 'Pharmacist']}>
                      <InvoiceManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="returns"
                  element={
                    <RoleRouteGuard featureKey="returns" allowedRoles={['Admin', 'Pharmacist']}>
                      <ReturnExchangePage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="shifts"
                  element={
                    <RoleRouteGuard featureKey="shifts" allowedRoles={['Admin', 'Pharmacist']}>
                      <ShiftManagementPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 5. Báo cáo thống kê (BC01–BC05) */}
                <Route
                  path="reports/inventory"
                  element={
                    <RoleRouteGuard featureKey="reports-inventory" allowedRoles={['Admin', 'WarehouseManager']}>
                      <StockExpiryReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/procurement"
                  element={
                    <RoleRouteGuard featureKey="reports-procurement" allowedRoles={['Admin', 'WarehouseManager']}>
                      <ProcurementDebtReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/revenue"
                  element={
                    <RoleRouteGuard featureKey="reports-revenue" allowedRoles={['Admin', 'Pharmacist']}>
                      <RevenueReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/prescriptions"
                  element={
                    <RoleRouteGuard featureKey="reports-prescriptions" allowedRoles={['Admin', 'Pharmacist']}>
                      <PrescriptionReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route path="reports/customers" element={<Navigate to="/reports/prescriptions" replace />} />
                <Route
                  path="reports/profit"
                  element={
                    <RoleRouteGuard featureKey="reports-profit" allowedRoles={['Admin']}>
                      <ProfitSummaryReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/excel-template"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <ConfigurationManagementPage defaultTab="excel" />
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
