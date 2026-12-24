using NhaThuoc.HaTang.CauHinh;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.HaTang.XuatBaoCao;
using NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;
using NhaThuoc.HaTang.KhoDuLieu.BanHang;
using NhaThuoc.HaTang.KhoDuLieu.HeThong;
using NhaThuoc.HaTang.BaoMat;
using NhaThuoc.KhoThuoc.MauThietKe;
using NhaThuoc.KhoThuoc.KhoDuLieu;
using NhaThuoc.KhoThuoc.DichVu;
using NhaThuoc.BanHang.MauThietKe;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.WebApi.DichVu;

namespace NhaThuoc.WebApi.TiemPhuThuoc;

/// <summary>
/// Điểm lắp ráp Dependency Injection (DI) duy nhất cho ASP.NET Core Web API (TV1 ↔ TV2).
/// - Đọc 01 tệp cấu hình duy nhất qua BoNapCauHinhUngDung (0 hard-code).
/// - Đăng ký đủ 4 mẫu GoF (Factory Method, Strategy, Observer, Facade) và 2 điểm mở Live OCP 1 dòng.
/// - Phân tách chuẩn Singleton (stateless repos, config, event bus, observers) và Scoped (INguoiDungHienTai, IDonViCongViec, Services).
/// </summary>
public static class CauHinhPhuThuoc
{
    public static IServiceCollection ThemDichVuNhaThuoc(
        this IServiceCollection services,
        string thuMucGocNoiDung)
    {
        string duongDanCauHinh = XacDinhDuongDanCauHinh(thuMucGocNoiDung);
        CauHinhUngDungNhaThuoc cauHinh = BoNapCauHinhUngDung.NapCauHinh(duongDanCauHinh);

        services.AddSingleton(cauHinh);
        services.AddSingleton<NhaMayKetNoiSql>();
        services.AddSingleton<ICungCapCauHinhHeThong>(_ =>
            new BoCungCapCauHinhHeThong(BoCungCapCauHinhHeThong.TuCauHinhUngDung(cauHinh)));
        services.AddSingleton<IKhoMaTranPhanQuyen, KhoMaTranPhanQuyenSql>();
        services.AddSingleton<ICungCapMaTranPhanQuyen>(nhaCungCapDichVu =>
        {
            IKhoMaTranPhanQuyen kho = nhaCungCapDichVu.GetRequiredService<IKhoMaTranPhanQuyen>();
            IReadOnlyList<MucMaTranPhanQuyen> cacMucCsdl = kho.LayTatCa(out DateTime? capNhatLanCuoiLuc, out string? tenNguoiCapNhatCuoi);
            IReadOnlyList<MucMaTranPhanQuyen> banDau = BoCungCapMaTranPhanQuyen.TaoDanhSachBanDau(DichVuMaTranPhanQuyen.DanhSachMacDinh, cacMucCsdl);
            return new BoCungCapMaTranPhanQuyen(banDau, capNhatLanCuoiLuc, tenNguoiCapNhatCuoi);
        });
        services.AddSingleton<IBoBamMatKhau, BoBamMatKhauPbkdf2>();
        services.AddSingleton<ITrucSuKienNhaThuoc, TrucSuKienNhaThuoc>();
        services.AddSingleton<BoKiemToanChungTu>();
        services.AddSingleton<BoPhanBoFefo>();

        // GoF Factory Method — Live OCP #1 (TV1): thêm BoXuatCsv chỉ cần 1 dòng tại đây
        services.AddSingleton(nhaCungCapDichVu => new NhaMayXuatBaoCaoFactory(
        [
            new BoXuatExcel(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>()),
            new BoXuatPdf()
        ]));

        // GoF Observer (Singleton gắn với ITrucSuKienNhaThuoc)
        services.AddSingleton(nhaCungCapDichVu => new QuanSatTonThapObserver(
            nhaCungCapDichVu.GetRequiredService<ITrucSuKienNhaThuoc>(),
            tuDongDangKy: true));
        services.AddSingleton(nhaCungCapDichVu => new QuanSatCanHanObserver(
            nhaCungCapDichVu.GetRequiredService<ITrucSuKienNhaThuoc>(),
            cauHinh.SoNgayCanhBaoCanHan,
            tuDongDangKy: true,
            cungCapSoNgayCanhBao: () => nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>().HienTai.SoNgayCanhBaoCanHan));
        services.AddSingleton(nhaCungCapDichVu => new QuanSatDashboardObserver(
            nhaCungCapDichVu.GetRequiredService<ITrucSuKienNhaThuoc>(),
            tuDongDangKy: true));
        services.AddSingleton<BoPhatSuKienThoiGianThuc>();

        // 13 core ADO.NET repositories (plus KhoMaTranPhanQuyenSql registered above = 14 total)
        services.AddSingleton<IKhoThuoc, KhoThuocSql>();
        services.AddSingleton<IKhoQuyDoiDonViThuoc, KhoQuyDoiDonViThuocSql>();
        services.AddSingleton<IKhoLoThuoc, KhoLoThuocSql>();
        services.AddSingleton<IKhoNhaCungCap, KhoNhaCungCapSql>();
        services.AddSingleton<IKhoPhieuNhap, KhoPhieuNhapSql>();
        services.AddSingleton<IKhoPhieuXuatHuy, KhoPhieuXuatHuySql>();
        services.AddSingleton<IKhoPhieuThanhToanCongNo, KhoPhieuThanhToanCongNoSql>();

        services.AddSingleton<IKhoNguoiDung, KhoNguoiDungSql>();
        services.AddSingleton<IKhoKhachHang, KhoKhachHangSql>();
        services.AddSingleton<IKhoKhuyenMai, KhoKhuyenMaiSql>();
        services.AddSingleton<IKhoHoaDon, KhoHoaDonSql>();
        services.AddSingleton<IKhoPhieuDoiTra, KhoPhieuDoiTraSql>();
        services.AddSingleton<IKhoBaoCaoTongHop, KhoBaoCaoTongHopSql>();

        // Scoped per HTTP request: RBAC Context & ACID UnitOfWork
        services.AddScoped<INguoiDungHienTai, NguCanhNguoiDungHienTai>();
        services.AddScoped<IDonViCongViec, DonViCongViecSql>();

        // GoF Strategy — Live OCP #2 (TV2): thêm chien luoc giam gia moi chỉ cần 1 dòng tại đây
        services.AddScoped(nhaCungCapDichVu => new BoChonChienLuocGiamGia(
        [
            new KhongGiamGiaStrategy(),
            new GiamGiaHangThanhVienStrategy(),
            new GiamGiaDonLonStrategy(nhaCungCapDichVu.GetRequiredService<ICungCapCauHinhHeThong>())
        ], nhaCungCapDichVu.GetRequiredService<IKhoKhuyenMai>()));

        // Services TV1 (Inventory)
        services.AddScoped<DichVuKho>();
        services.AddScoped<IDichVuKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
        services.AddScoped<IDichVuTruyVanKho>(nhaCungCapDichVu => nhaCungCapDichVu.GetRequiredService<DichVuKho>());
        services.AddScoped<DichVuDanhMuc>();
        services.AddScoped<DichVuNhapKho>();
        services.AddScoped<DichVuXuatHuy>();
        services.AddScoped<DichVuCongNoNcc>();
        services.AddScoped<DichVuLoThuoc>();
        services.AddScoped<DichVuBaoCaoKho>();

        // GoF Facade (Cầu nối TV2 → TV1 trong 1 ACID Transaction)
        services.AddScoped<ThanhToanFacade>();

        // Services TV2 (Sales & Consolidated Reports)
        services.AddScoped<DichVuXacThucNguoiDung>();
        services.AddScoped<DichVuKhachHang>();
        services.AddScoped<DichVuKhuyenMai>();
        services.AddScoped<DichVuBanHang>();
        services.AddScoped<DichVuDoiTra>();
        services.AddScoped<DichVuBaoCaoTongHop>();
        services.AddScoped<DichVuVietQr>();
        services.AddScoped<DichVuMaTranPhanQuyen>();

        return services;
    }

    private static string XacDinhDuongDanCauHinh(string thuMucGocNoiDung)
    {
        string? duongDanMoiTruong = Environment.GetEnvironmentVariable(BoNapCauHinhUngDung.BienMoiTruongDuongDanCauHinh);
        if (!string.IsNullOrWhiteSpace(duongDanMoiTruong) && File.Exists(duongDanMoiTruong.Trim()))
        {
            return Path.GetFullPath(duongDanMoiTruong.Trim());
        }

        string[] cacUngVien =
        [
            Path.Combine(thuMucGocNoiDung, BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
            Path.Combine(AppContext.BaseDirectory, BoNapCauHinhUngDung.TenTepCauHinhMacDinh),
            Path.Combine(thuMucGocNoiDung, "appsettings.example.json"),
            Path.Combine(AppContext.BaseDirectory, "appsettings.example.json")
        ];

        foreach (string ungVien in cacUngVien)
        {
            if (File.Exists(ungVien))
            {
                return ungVien;
            }
        }

        return BoNapCauHinhUngDung.XacDinhDuongDanTepCauHinh();
    }
}
