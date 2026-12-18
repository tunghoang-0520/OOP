import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'sonner';
import { AuthProvider } from './context/AuthContext';
import { AlertStreamProvider } from './context/AlertStreamContext';
import { RoleRouteGuard } from './features/auth/RoleRouteGuard';
import { LoginPage } from './features/auth/LoginPage';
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
import { CustomerReportPage } from './features/sales/CustomerReportPage';
import { ProfitSummaryReportPage } from './features/sales/ProfitSummaryReportPage';
import { VietQrSettingsPage } from './features/sales/VietQrSettingsPage';
import { ExcelReportTemplatePage } from './features/system/ExcelReportTemplatePage';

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
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <UserManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="vietqr-settings"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <VietQrSettingsPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 2. Danh mục */}
                <Route
                  path="drugs"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <DrugCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="suppliers"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager']}>
                      <SupplierCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="customers"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <CustomerCatalogPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="promotions"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <PromotionCatalogPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 3. Kho thuốc (TV1) */}
                <Route
                  path="imports"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager']}>
                      <ImportReceiptPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="batches"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager', 'Pharmacist']}>
                      <DrugBatchManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="disposals"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager']}>
                      <StockDisposalPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="debt-payments"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager']}>
                      <SupplierDebtPaymentPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 4. Bán thuốc (TV2) */}
                <Route
                  path="pos"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'Pharmacist']}>
                      <PosCheckoutPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="invoices"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'Pharmacist']}>
                      <InvoiceManagementPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="returns"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'Pharmacist']}>
                      <ReturnExchangePage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="shifts"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'Pharmacist']}>
                      <ShiftManagementPage />
                    </RoleRouteGuard>
                  }
                />

                {/* 5. Báo cáo thống kê (BC01–BC05) */}
                <Route
                  path="reports/inventory"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager']}>
                      <StockExpiryReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/procurement"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'WarehouseManager']}>
                      <ProcurementDebtReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/revenue"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'Pharmacist']}>
                      <RevenueReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/customers"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin', 'Pharmacist']}>
                      <CustomerReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/profit"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <ProfitSummaryReportPage />
                    </RoleRouteGuard>
                  }
                />
                <Route
                  path="reports/excel-template"
                  element={
                    <RoleRouteGuard allowedRoles={['Admin']}>
                      <ExcelReportTemplatePage />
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
