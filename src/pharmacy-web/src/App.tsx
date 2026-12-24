import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { Toaster } from 'sonner';
import { NhaCungCapXacThuc } from './nguCanh/NguCanhXacThuc';
import { NhaCungCapCanhBao } from './nguCanh/NguCanhCanhBao';
import { BaoVeTuyenVaiTro } from './tinhNang/xacThuc/BaoVeTuyenVaiTro';
import { TrangDangNhap } from './tinhNang/xacThuc/TrangDangNhap';
import { TrangDoiMatKhau } from './tinhNang/xacThuc/TrangDoiMatKhau';
import { KhungGiaoDienChinh } from './tinhNang/boCuc/KhungGiaoDienChinh';
import { TrangBangDieuKhien } from './tinhNang/bangDieuKhien/TrangBangDieuKhien';
import { TrangDanhMucThuoc } from './tinhNang/khoThuoc/TrangDanhMucThuoc';
import { TrangDanhMucNhaCungCap } from './tinhNang/khoThuoc/TrangDanhMucNhaCungCap';
import { ImportReceiptPage } from './tinhNang/khoThuoc/TrangPhieuNhapKho';
import { TrangQuanLyLoThuoc } from './tinhNang/khoThuoc/TrangQuanLyLoThuoc';
import { StockDisposalPage } from './tinhNang/khoThuoc/TrangXuatHuyKho';
import { TrangThanhToanCongNoNcc } from './tinhNang/khoThuoc/TrangThanhToanCongNoNcc';
import { TrangBaoCaoTonKhoCanHan } from './tinhNang/khoThuoc/TrangBaoCaoTonKhoCanHan';
import { TrangBaoCaoNhapHangCongNo } from './tinhNang/khoThuoc/TrangBaoCaoNhapHangCongNo';
import { TrangQuanLyNguoiDung } from './tinhNang/banHang/TrangQuanLyNguoiDung';
import { TrangDanhMucKhachHang } from './tinhNang/banHang/TrangDanhMucKhachHang';
import { TrangDanhMucKhuyenMai } from './tinhNang/banHang/TrangDanhMucKhuyenMai';
import { TrangBanHangTaiQuay } from './tinhNang/banHang/TrangBanHangTaiQuay';
import { TrangDoiTraHang } from './tinhNang/banHang/TrangDoiTraHang';
import { TrangQuanLyHoaDon } from './tinhNang/banHang/TrangQuanLyHoaDon';
import { TrangBaoCaoDoanhThu } from './tinhNang/banHang/TrangBaoCaoDoanhThu';
import { TrangBaoCaoDonThuoc } from './tinhNang/banHang/TrangBaoCaoDonThuoc';
import { TrangBaoCaoLoiNhuan } from './tinhNang/banHang/TrangBaoCaoLoiNhuan';
import { TrangQuanLyPhanQuyen } from './tinhNang/heThong/TrangQuanLyPhanQuyen';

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
      <NhaCungCapXacThuc>
        <NhaCungCapCanhBao>
          <BrowserRouter>
            <Routes>
              <Route path="/login" element={<TrangDangNhap />} />

              <Route
                path="/"
                element={
                  <BaoVeTuyenVaiTro>
                    <KhungGiaoDienChinh />
                  </BaoVeTuyenVaiTro>
                }
              >
                <Route index element={<TrangBangDieuKhien />} />

                {/* 1. Quản trị hệ thống */}
                <Route
                  path="users"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="users" vaiTroChoPhep={['QuanTriVien']}>
                      <TrangQuanLyNguoiDung />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="permissions"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="permissions" vaiTroChoPhep={['QuanTriVien']}>
                      <TrangQuanLyPhanQuyen />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="change-password"
                  element={
                    <BaoVeTuyenVaiTro>
                      <TrangDoiMatKhau />
                    </BaoVeTuyenVaiTro>
                  }
                />

                {/* 2. Danh mục */}
                <Route
                  path="drugs"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="drugs" vaiTroChoPhep={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <TrangDanhMucThuoc />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="suppliers"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="suppliers" vaiTroChoPhep={['QuanTriVien', 'ThuKho']}>
                      <TrangDanhMucNhaCungCap />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="customers"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="customers" vaiTroChoPhep={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <TrangDanhMucKhachHang />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="promotions"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="promotions" vaiTroChoPhep={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <TrangDanhMucKhuyenMai />
                    </BaoVeTuyenVaiTro>
                  }
                />

                {/* 3. Kho thuốc (TV1) */}
                <Route
                  path="imports"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="imports" vaiTroChoPhep={['QuanTriVien', 'ThuKho']}>
                      <ImportReceiptPage />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="batches"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="batches" vaiTroChoPhep={['QuanTriVien', 'ThuKho', 'DuocSi']}>
                      <TrangQuanLyLoThuoc />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="disposals"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="disposals" vaiTroChoPhep={['QuanTriVien', 'ThuKho']}>
                      <StockDisposalPage />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="debt-payments"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="debt-payments" vaiTroChoPhep={['QuanTriVien', 'ThuKho']}>
                      <TrangThanhToanCongNoNcc />
                    </BaoVeTuyenVaiTro>
                  }
                />

                {/* 4. Bán thuốc (TV2) */}
                <Route
                  path="pos"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="pos" vaiTroChoPhep={['QuanTriVien', 'DuocSi']}>
                      <TrangBanHangTaiQuay />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="invoices"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="invoices" vaiTroChoPhep={['QuanTriVien', 'DuocSi']}>
                      <TrangQuanLyHoaDon />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="returns"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="returns" vaiTroChoPhep={['QuanTriVien', 'DuocSi']}>
                      <TrangDoiTraHang />
                    </BaoVeTuyenVaiTro>
                  }
                />

                {/* 5. Báo cáo Kho (BC01–BC02) */}
                <Route
                  path="reports/inventory"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="reports-inventory" vaiTroChoPhep={['QuanTriVien', 'ThuKho']}>
                      <TrangBaoCaoTonKhoCanHan />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="reports/procurement"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="reports-procurement" vaiTroChoPhep={['QuanTriVien', 'ThuKho']}>
                      <TrangBaoCaoNhapHangCongNo />
                    </BaoVeTuyenVaiTro>
                  }
                />
                {/* 6. Báo cáo Doanh Thu (BC03–BC05) */}
                <Route
                  path="reports/revenue"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="reports-revenue" vaiTroChoPhep={['QuanTriVien', 'DuocSi']}>
                      <TrangBaoCaoDoanhThu />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route
                  path="reports/prescriptions"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="reports-prescriptions" vaiTroChoPhep={['QuanTriVien', 'DuocSi']}>
                      <TrangBaoCaoDonThuoc />
                    </BaoVeTuyenVaiTro>
                  }
                />
                <Route path="reports/customers" element={<Navigate to="/reports/prescriptions" replace />} />
                <Route
                  path="reports/profit"
                  element={
                    <BaoVeTuyenVaiTro maChucNang="reports-profit" vaiTroChoPhep={['QuanTriVien']}>
                      <TrangBaoCaoLoiNhuan />
                    </BaoVeTuyenVaiTro>
                  }
                />

                <Route path="*" element={<Navigate to="/" replace />} />
              </Route>
            </Routes>
          </BrowserRouter>
          <Toaster position="top-right" richColors closeButton />
        </NhaCungCapCanhBao>
      </NhaCungCapXacThuc>
    </QueryClientProvider>
  );
}

export default App;
