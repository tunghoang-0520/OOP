import React, { useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  Archive,
  BarChart3,
  Bell,
  Boxes,
  ChevronDown,
  ClipboardList,
  CreditCard,
  FileText,
  KeyRound,
  LogOut,
  PackageCheck,
  Pill,
  RefreshCw,
  RotateCcw,
  Settings,
  ShieldCheck,
  ShoppingCart,
  Tag,
  Trash2,
  TrendingUp,
  Truck,
  User,
  Users,
  Wallet,
} from 'lucide-react';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import { useLuongCanhBao } from '../../nguCanh/NguCanhCanhBao';
import { dinhDangNgayGio, dichVaiTro, type VaiTroNguoiDung } from '../../thuVien/dinhDang';
import { gopLop } from '../../thuVien/gopLop';
import { useHoSoNhaThuoc } from '../heThong/useHoSoNhaThuoc';
import { layVaiTroChoPhepTuMaTran, useMaTranPhanQuyen } from '../heThong/useMaTranPhanQuyen';

type MaNhom = 'SAL' | 'INV' | 'CAT' | 'RPT_INV' | 'RPT_REV' | 'SYS';

interface DacTaDieuHuong {
  maChucNang: string;
  duongDan: string;
  nhan: string;
  nhom: MaNhom;
  bieuTuong: React.ReactNode;
  cacVaiTro: VaiTroNguoiDung[];
}

interface DacTaPhanNhom {
  ma: MaNhom;
  cum: 'CORE' | 'MONITOR';
  tieuDe: string;
  phuDe: string;
  bieuTuong: React.ReactNode;
}

const DANH_SACH_DIEU_HUONG: DacTaDieuHuong[] = [
  // 4. Quản lý bán thuốc (BFD)
  { maChucNang: 'pos', duongDan: '/pos', nhan: 'Bán thuốc', nhom: 'SAL', bieuTuong: <ShoppingCart className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi'] },
  { maChucNang: 'invoices', duongDan: '/invoices', nhan: 'Quản lý Hóa đơn', nhom: 'SAL', bieuTuong: <FileText className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi'] },
  { maChucNang: 'returns', duongDan: '/returns', nhan: 'Trả hàng', nhom: 'SAL', bieuTuong: <RotateCcw className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi'] },

  // 3. Quản lý kho thuốc (BFD)
  { maChucNang: 'imports', duongDan: '/imports', nhan: 'Quản lý Nhập kho', nhom: 'INV', bieuTuong: <Archive className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho'] },
  { maChucNang: 'batches', duongDan: '/batches', nhan: 'Quản lý Lô thuốc', nhom: 'INV', bieuTuong: <Boxes className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho', 'DuocSi'] },
  { maChucNang: 'disposals', duongDan: '/disposals', nhan: 'Kiểm kê và Xuất hủy', nhom: 'INV', bieuTuong: <Trash2 className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho'] },
  { maChucNang: 'debt-payments', duongDan: '/debt-payments', nhan: 'Thanh toán Công nợ', nhom: 'INV', bieuTuong: <CreditCard className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho'] },

  // 2. Quản lý thông tin danh mục (BFD)
  { maChucNang: 'drugs', duongDan: '/drugs', nhan: 'Quản lý Danh mục Thuốc', nhom: 'CAT', bieuTuong: <Pill className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho', 'DuocSi'] },
  { maChucNang: 'suppliers', duongDan: '/suppliers', nhan: 'Quản lý Nhà cung cấp', nhom: 'CAT', bieuTuong: <Truck className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho'] },
  { maChucNang: 'customers', duongDan: '/customers', nhan: 'Quản lý Khách hàng', nhom: 'CAT', bieuTuong: <Users className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi', 'ThuKho'] },
  { maChucNang: 'promotions', duongDan: '/promotions', nhan: 'Quản lý Khuyến mãi', nhom: 'CAT', bieuTuong: <Tag className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi', 'ThuKho'] },

  // 5. Báo cáo Kho (BC01–BC02)
  { maChucNang: 'reports-inventory', duongDan: '/reports/inventory', nhan: 'Báo cáo Tồn kho', nhom: 'RPT_INV', bieuTuong: <PackageCheck className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho'] },
  { maChucNang: 'reports-procurement', duongDan: '/reports/procurement', nhan: 'Báo cáo Nhập hàng', nhom: 'RPT_INV', bieuTuong: <Wallet className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho'] },

  // 6. Báo cáo Doanh Thu (BC03–BC05)
  { maChucNang: 'reports-revenue', duongDan: '/reports/revenue', nhan: 'Báo cáo Doanh thu', nhom: 'RPT_REV', bieuTuong: <BarChart3 className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi'] },
  { maChucNang: 'reports-prescriptions', duongDan: '/reports/prescriptions', nhan: 'Báo cáo Đơn thuốc', nhom: 'RPT_REV', bieuTuong: <ClipboardList className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'DuocSi'] },
  { maChucNang: 'reports-profit', duongDan: '/reports/profit', nhan: 'Báo cáo Lợi nhuận', nhom: 'RPT_REV', bieuTuong: <TrendingUp className="w-4 h-4" />, cacVaiTro: ['QuanTriVien'] },

  // 1. Quản trị hệ thống (BFD)
  { maChucNang: 'users', duongDan: '/users', nhan: 'Quản lý Tài khoản', nhom: 'SYS', bieuTuong: <Users className="w-4 h-4" />, cacVaiTro: ['QuanTriVien'] },
  { maChucNang: 'permissions', duongDan: '/permissions', nhan: 'Phân quyền', nhom: 'SYS', bieuTuong: <ShieldCheck className="w-4 h-4" />, cacVaiTro: ['QuanTriVien'] },
  { maChucNang: 'profile', duongDan: '/change-password', nhan: 'Đổi mật khẩu', nhom: 'SYS', bieuTuong: <KeyRound className="w-4 h-4" />, cacVaiTro: ['QuanTriVien', 'ThuKho', 'DuocSi'] },
];

const CAC_PHAN_NHOM: DacTaPhanNhom[] = [
  { ma: 'SAL', cum: 'CORE', tieuDe: 'Quản lý Bán thuốc', phuDe: 'POS, đơn thuốc, hoàn trả', bieuTuong: <ShoppingCart className="w-4 h-4" /> },
  { ma: 'INV', cum: 'CORE', tieuDe: 'Quản lý Kho thuốc', phuDe: 'Nhập kho, lô FEFO, hủy, công nợ', bieuTuong: <Boxes className="w-4 h-4" /> },
  { ma: 'CAT', cum: 'CORE', tieuDe: 'Quản lý Danh mục', phuDe: 'Thuốc, nhà CC, khách hàng, KM', bieuTuong: <Pill className="w-4 h-4" /> },
  { ma: 'RPT_INV', cum: 'MONITOR', tieuDe: 'Báo cáo Kho', phuDe: 'Tồn kho, nhập hàng', bieuTuong: <PackageCheck className="w-4 h-4" /> },
  { ma: 'RPT_REV', cum: 'MONITOR', tieuDe: 'Báo cáo Doanh Thu', phuDe: 'Doanh thu, đơn thuốc, lợi nhuận', bieuTuong: <BarChart3 className="w-4 h-4" /> },
  { ma: 'SYS', cum: 'MONITOR', tieuDe: 'Quản trị Hệ thống', phuDe: 'Tài khoản, vai trò và phân quyền RBAC', bieuTuong: <Settings className="w-4 h-4" /> },
];

export function KhungGiaoDienChinh() {
  const { nguoiDung, dangXuat } = useXacThuc();
  const { cacCanhBao, lamMoiNgay } = useLuongCanhBao();
  const { hoSo: hoSoNhaThuoc } = useHoSoNhaThuoc();
  const { data: maTranPhanQuyen } = useMaTranPhanQuyen();
  const dieuHuong = useNavigate();
  const viTri = useLocation();
  const thamChieuDieuHuong = useRef<HTMLDivElement>(null);
  const thamChieuChuong = useRef<HTMLDivElement>(null);

  const [nhomDangMo, setNhomDangMo] = useState<MaNhom | null>(null);
  const [chuongDangMo, setChuongDangMo] = useState(false);
  const [dangLamMoiCanhBao, setDangLamMoiCanhBao] = useState(false);

  const xuLyLamMoiCanhBao = async () => {
    if (dangLamMoiCanhBao) return;
    setDangLamMoiCanhBao(true);
    try {
      await lamMoiNgay();
    } finally {
      setDangLamMoiCanhBao(false);
    }
  };

  const soKhanCap = cacCanhBao.filter((canhBao) => canhBao.mucDo === 'NghiemTrong').length;
  const soCanhBao = cacCanhBao.filter((canhBao) => canhBao.mucDo === 'CanhBao').length;
  const tongSoCanhBao = cacCanhBao.length;

  useEffect(() => {
    setNhomDangMo(null);
    setChuongDangMo(false);
  }, [viTri.pathname]);

  useEffect(() => {
    const xuLyNhanNgoai = (suKien: MouseEvent) => {
      if (thamChieuDieuHuong.current && !thamChieuDieuHuong.current.contains(suKien.target as Node)) {
        setNhomDangMo(null);
      }
      if (thamChieuChuong.current && !thamChieuChuong.current.contains(suKien.target as Node)) {
        setChuongDangMo(false);
      }
    };
    const xuLyPhimEscape = (suKien: KeyboardEvent) => {
      if (suKien.key === 'Escape') {
        setNhomDangMo(null);
        setChuongDangMo(false);
      }
    };
    document.addEventListener('mousedown', xuLyNhanNgoai);
    window.addEventListener('keydown', xuLyPhimEscape);
    return () => {
      document.removeEventListener('mousedown', xuLyNhanNgoai);
      window.removeEventListener('keydown', xuLyPhimEscape);
    };
  }, []);

  const xuLyDangXuat = async () => {
    await dangXuat();
    dieuHuong('/login', { replace: true });
  };

  const xuLyNhanNhom = (maNhom: MaNhom, cacMuc: DacTaDieuHuong[]) => {
    if (maNhom !== 'SYS' && cacMuc.length === 1) {
      dieuHuong(cacMuc[0].duongDan);
      setNhomDangMo(null);
      return;
    }
    if (maNhom === 'SYS' || cacMuc.length > 1) {
      setNhomDangMo((truoc) => (truoc === maNhom ? null : maNhom));
    }
  };

  const hienThiPhanNhom = (phanNhom: DacTaPhanNhom) => {
    const cacMuc = DANH_SACH_DIEU_HUONG.filter((muc) => {
      if (muc.nhom !== phanNhom.ma || !nguoiDung) return false;
      const cacVaiTroChoPhep =
        layVaiTroChoPhepTuMaTran(maTranPhanQuyen?.cacMuc, muc.maChucNang, muc.cacVaiTro) ??
        muc.cacVaiTro;
      return cacVaiTroChoPhep.includes(nguoiDung.vaiTro);
    });
    if (phanNhom.ma !== 'SYS' && cacMuc.length === 0) return null;

    const coMucDangChon = cacMuc.some((muc) => viTri.pathname.startsWith(muc.duongDan));
    const laMucDon = phanNhom.ma !== 'SYS' && cacMuc.length === 1;
    const dangMo = !laMucDon && nhomDangMo === phanNhom.ma;

    return (
      <div key={phanNhom.ma} className="relative">
        <button
          type="button"
          onClick={() => xuLyNhanNhom(phanNhom.ma, cacMuc)}
          className={gopLop(
            'flex items-center gap-1 px-2 xl:px-2.5 py-1.5 rounded-lg text-[11px] xl:text-xs font-semibold transition-all cursor-pointer whitespace-nowrap',
            coMucDangChon
              ? 'bg-primary-container text-white shadow-xs'
              : dangMo
                ? 'bg-primary/10 text-primary'
                : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface'
          )}
        >
          <span className="shrink-0">{phanNhom.bieuTuong}</span>
          <span>{phanNhom.tieuDe}</span>
          {!laMucDon && (
            <ChevronDown
              className={gopLop(
                'w-3.5 h-3.5 shrink-0 transition-transform duration-150',
                dangMo && 'rotate-180'
              )}
            />
          )}
        </button>

        {dangMo && (
          <div className="absolute left-0 top-full pt-1.5 z-50">
            <div className="w-60 bg-surface-lowest border border-border-hairline rounded-xl shadow-clinical-lg p-1.5 space-y-0.5">
              {cacMuc.map((muc) => (
                <NavLink
                  key={muc.duongDan}
                  to={muc.duongDan}
                  onClick={() => setNhomDangMo(null)}
                  className={({ isActive }) =>
                    gopLop(
                      'flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs transition-all',
                      isActive
                        ? 'bg-primary-container text-white font-semibold shadow-xs'
                        : 'text-on-surface-variant hover:bg-surface-low hover:text-on-surface font-medium'
                    )
                  }
                >
                  <span className="shrink-0">{muc.bieuTuong}</span>
                  <span className="truncate">{muc.nhan}</span>
                </NavLink>
              ))}
              {phanNhom.ma === 'SYS' && (
                <button
                  type="button"
                  onClick={() => {
                    setNhomDangMo(null);
                    void xuLyDangXuat();
                  }}
                  className="w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs font-medium text-on-surface-variant hover:bg-surface-low hover:text-on-surface transition-all cursor-pointer"
                >
                  <LogOut className="w-4 h-4 shrink-0" />
                  <span className="truncate">Đăng xuất</span>
                </button>
              )}
            </div>
          </div>
        )}
      </div>
    );
  };

  return (
    <div className="min-h-screen bg-surface flex flex-col">
      {/* Thanh đầu trang cố định */}
      <header className="sticky top-0 h-16 glass-topbar border-b border-border-hairline/80 z-30 px-3 lg:px-5 flex items-center justify-between gap-2 shadow-[0_1px_8px_-2px_rgba(11,28,48,0.04)]">
        <div className="flex items-center gap-2.5 min-w-0 flex-1">
          <div className="flex items-center gap-2.5 shrink-0">
            <button
              type="button"
              onClick={() => dieuHuong('/')}
              title={`${hoSoNhaThuoc.tenNhaThuoc} — Tổng quan`}
              className="cursor-pointer shrink-0"
            >
              {hoSoNhaThuoc.duongDanLogoNhaThuoc ? (
                <img
                  src={hoSoNhaThuoc.duongDanLogoNhaThuoc}
                  alt={hoSoNhaThuoc.tenNhaThuoc}
                  className="w-9 h-9 rounded-xl object-contain bg-white border border-border-hairline p-0.5 shadow-sm"
                />
              ) : (
                <div className="w-9 h-9 rounded-xl bg-primary flex items-center justify-center text-white shadow-sm">
                  <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
                    <path d="M12 4v16M4 12h16" strokeLinecap="round" />
                  </svg>
                </div>
              )}
            </button>
            <button
              type="button"
              onClick={() => dieuHuong('/')}
              title={`${hoSoNhaThuoc.tenNhaThuoc} — Tổng quan`}
              className="hidden 2xl:flex flex-col min-w-0 text-left hover:opacity-80 transition-opacity cursor-pointer"
            >
              <span className="font-headline text-sm font-bold text-primary leading-tight truncate max-w-[160px]">
                {hoSoNhaThuoc.tenNhaThuoc}
              </span>
            </button>
          </div>

          <div className="h-6 w-px bg-outline-variant/60 hidden md:block shrink-0" />

          <nav ref={thamChieuDieuHuong} className="flex items-center gap-0.5 xl:gap-1 flex-nowrap min-w-0">
            {CAC_PHAN_NHOM.map(hienThiPhanNhom)}
          </nav>
        </div>

        <div className="flex items-center gap-2 shrink-0">
          <div ref={thamChieuChuong} className="relative">
            <button
              type="button"
              onClick={() => setChuongDangMo((truoc) => !truoc)}
              aria-label="Cảnh báo kho thuốc"
              title="Cảnh báo tồn kho thấp & cận hạn"
              className={gopLop(
                'relative w-9 h-9 rounded-full border border-border-hairline bg-surface-low/60 flex items-center justify-center text-on-surface-variant hover:text-primary hover:bg-primary/8 hover:border-primary/30 transition-all duration-150 cursor-pointer',
                chuongDangMo && 'border-primary/40 text-primary bg-primary/10 shadow-xs'
              )}
            >
              <Bell className="w-[17px] h-[17px]" strokeWidth={1.9} />
              {tongSoCanhBao > 0 && (
                <span
                  className={gopLop(
                    'absolute -top-0.5 -right-0.5 min-w-[18px] h-[18px] px-1 rounded-full text-[10px] font-bold leading-none tabular-nums text-white flex items-center justify-center ring-2 ring-surface-lowest shadow-xs',
                    soKhanCap > 0 ? 'bg-rose-500' : soCanhBao > 0 ? 'bg-amber-500' : 'bg-primary'
                  )}
                >
                  {tongSoCanhBao > 99 ? '99+' : tongSoCanhBao}
                </span>
              )}
            </button>

            {chuongDangMo && (
              <div className="absolute right-0 top-full pt-2 z-50 animate-fade-slide-in">
                <div className="w-80 sm:w-[23rem] bg-surface-lowest border border-border-hairline rounded-2xl shadow-clinical-lg overflow-hidden">
                  <div className="px-4 py-3 border-b border-border-hairline/80 bg-surface-low/65 flex items-center justify-between gap-2">
                    <div className="flex items-center gap-2">
                      <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0" />
                      <span className="text-[13px] font-bold text-on-surface tracking-tight">
                        Cảnh báo kho
                      </span>
                      <span className="px-1.5 py-0.5 rounded-full bg-surface-container text-[10px] font-bold tabular-nums text-on-surface-variant">
                        {tongSoCanhBao}
                      </span>
                    </div>
                    <div className="flex items-center gap-1.5 text-[10px] font-semibold">
                      {soKhanCap > 0 && (
                        <span className="px-2 py-0.5 rounded-full bg-rose-50 text-rose-700 border border-rose-200/70 tabular-nums">
                          {soKhanCap} khẩn cấp
                        </span>
                      )}
                      {soCanhBao > 0 && (
                        <span className="px-2 py-0.5 rounded-full bg-amber-50 text-amber-700 border border-amber-200/70 tabular-nums">
                          {soCanhBao} cảnh báo
                        </span>
                      )}
                      <button
                        type="button"
                        onClick={() => void xuLyLamMoiCanhBao()}
                        disabled={dangLamMoiCanhBao}
                        aria-label="Làm mới cảnh báo kho"
                        title="Làm mới cảnh báo"
                        className="p-1 rounded-full text-on-surface-variant hover:text-primary hover:bg-primary/10 transition-colors cursor-pointer disabled:opacity-50"
                      >
                        <RefreshCw
                          className={gopLop('w-3.5 h-3.5', dangLamMoiCanhBao && 'animate-spin')}
                        />
                      </button>
                    </div>
                  </div>

                  <div className="max-h-72 overflow-y-auto divide-y divide-border-hairline/60">
                    {cacCanhBao.length === 0 ? (
                      <div className="px-4 py-8 text-center text-xs text-outline">
                        Không có cảnh báo tồn kho thấp hoặc cận hạn.
                      </div>
                    ) : (
                      cacCanhBao.slice(0, 15).map((canhBao, chiSo) => (
                        <div
                          key={`${canhBao.danhMuc}-${canhBao.idThuoc}-${chiSo}`}
                          className="px-4 py-3 hover:bg-surface-low/60 transition-colors space-y-1.5"
                        >
                          <div className="flex items-start justify-between gap-2.5">
                            <span className="text-[12.5px] font-semibold text-on-surface leading-snug">
                              {canhBao.tieuDe}
                            </span>
                            <span
                              className={gopLop(
                                'shrink-0 px-2 py-0.5 rounded-full text-[10px] font-semibold whitespace-nowrap border',
                                canhBao.mucDo === 'NghiemTrong'
                                  ? 'bg-rose-50 text-rose-700 border-rose-200/70'
                                  : canhBao.mucDo === 'CanhBao'
                                    ? 'bg-amber-50 text-amber-700 border-amber-200/70'
                                    : 'bg-sky-50 text-sky-700 border-sky-200/70'
                              )}
                            >
                              {canhBao.mucDo === 'NghiemTrong'
                                ? 'Khẩn cấp'
                                : canhBao.mucDo === 'CanhBao'
                                  ? 'Cảnh báo'
                                  : 'Thông tin'}
                            </span>
                          </div>
                          <p className="text-[11.5px] text-on-surface-variant leading-relaxed">
                            {canhBao.thongDiep}
                          </p>
                          <div className="text-[10.5px] text-outline font-mono-data tabular-nums">
                            {dinhDangNgayGio(canhBao.thoiDiemPhatSinh)}
                          </div>
                        </div>
                      ))
                    )}
                  </div>

                  <div className="px-4 py-2.5 border-t border-border-hairline/80 bg-surface-low/45 flex items-center justify-between gap-2 text-xs font-semibold">
                    <Link
                      to="/batches"
                      onClick={() => setChuongDangMo(false)}
                      className="text-primary hover:underline underline-offset-2"
                    >
                      Xem Lô thuốc →
                    </Link>
                    <Link
                      to="/drugs"
                      onClick={() => setChuongDangMo(false)}
                      className="text-primary hover:underline underline-offset-2"
                    >
                      Danh mục Thuốc →
                    </Link>
                  </div>
                </div>
              </div>
            )}
          </div>

          <div className="flex items-center gap-2.5 px-2 py-1.5 rounded-xl">
            <div className="text-right hidden sm:block">
              <div className="text-xs font-bold text-on-surface leading-tight">{nguoiDung?.hoTen}</div>
              <div className="text-[11px] font-medium text-primary">{dichVaiTro(nguoiDung?.vaiTro)}</div>
            </div>
            <div className="w-9 h-9 rounded-full bg-surface-low border-2 border-primary/25 flex items-center justify-center text-primary relative shrink-0">
              <User className="w-4 h-4" />
              <span className="absolute bottom-0 right-0 w-2.5 h-2.5 rounded-full bg-tertiary ring-2 ring-surface-lowest" />
            </div>
          </div>
        </div>
      </header>

      {/* Khu vực nội dung chính */}
      <main
        className="flex-1 p-6 max-w-[1600px] w-full mx-auto animate-page-transition"
        key={viTri.pathname}
      >
        <Outlet />
      </main>
    </div>
  );
}
