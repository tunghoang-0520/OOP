using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.HaTang.DuLieu;
using NhaThuoc.HaTang.XuatBaoCao;
using NhaThuoc.HaTang.KhoDuLieu.KhoThuoc;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.DichVu;

namespace NhaThuoc.KiemThuTichHop.KhoThuoc;

[CollectionDefinition("SqlIntegration", DisableParallelization = true)]
public sealed class NhomKiemThuTichHopSql
{
}

[Collection("SqlIntegration")]
public sealed class KiemThuTichHopKho
{
    private static readonly DateTime NgayThamChieuCoDinh = new(2026, 12, 1);

    [Fact]
    public void IT01_DuyetPhieuNhapRoiPhanBoFefo_TaoLoVaTruChinhXacLoTrongSql()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoThuoc = new KhoThuocSql(nhaMay);
        var khoLoThuoc = new KhoLoThuocSql(nhaMay);
        var khoPhieuNhap = new KhoPhieuNhapSql(nhaMay);
        var khoNcc = new KhoNhaCungCapSql(nhaMay);
        var trucSuKien = new TrucSuKienGhiNhan();
        var nguCanh = new NguCanhNguoiDungKiemThu();
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);

        using var donViCongViec = new DonViCongViecSql(nhaMay);
        var dichVuNhapKho = new DichVuNhapKho(khoPhieuNhap, khoLoThuoc, khoNcc, khoThuoc, donViCongViec, nguCanh, trucSuKien);
        var dichVuKho = new DichVuKho(khoThuoc, khoLoThuoc, new BoPhanBoFefo(), trucSuKien);

        decimal congNoBanDau = khoNcc.LayTheoId(1)!.CongNoHienTai;
        var phieuNhapTam = new PhieuNhap("PN-IT01-FEFO", NgayThamChieuCoDinh, idNhaCungCap: 1, idNguoiLap: 2);
        phieuNhapTam.ThemDongChiTiet(
            idThuoc: 12,
            soLo: "LOT-IT01-FEFO",
            ngaySanXuat: new DateTime(2026, 6, 1),
            hanSuDung: new DateTime(2027, 1, 10), // Sớm hơn lô #12 (2028-06-12) và > +30 ngày (BR01)
            soLuong: 20,
            donGiaNhap: 58_000m,
            thoiDiemHienTai: NgayThamChieuCoDinh);

        int idPhieuNhapMoi = dichVuNhapKho.TaoPhieuNhapTam(phieuNhapTam);

        // Act 1: Duyệt phiếu nhập kho sinh lô mới + tăng công nợ NCC
        IReadOnlyList<LoThuoc> danhSachLoMoi = dichVuNhapKho.DuyetPhieuNhap(idPhieuNhapMoi, NgayThamChieuCoDinh);
        LoThuoc loMoi = Assert.Single(danhSachLoMoi);

        // Act 2: Phân bổ FEFO sang phân hệ Bán hàng (DichVuKho) trong DonViCongViecSql
        IReadOnlyList<KetQuaPhanBoLo> ketQuaPhanBo;
        donViCongViec.BatDauGiaoDich();
        try
        {
            ketQuaPhanBo = dichVuKho.PhanBoVaTruKhoFefo(12, 5, NgayThamChieuCoDinh, donViCongViec);
            donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            donViCongViec.HoanTacGiaoDich();
            throw;
        }

        // Assert
        KetQuaPhanBoLo loDaPhanBo = Assert.Single(ketQuaPhanBo);
        Assert.Equal("LOT-IT01-FEFO", loDaPhanBo.SoLo);
        Assert.Equal(5, loDaPhanBo.SoLuongPhanBo);

        LoThuoc? loTaiLai = khoLoThuoc.LayTheoId(loMoi.Id);
        Assert.NotNull(loTaiLai);
        Assert.Equal(15, loTaiLai.SoLuongTon);

        NhaCungCap? nccTaiLai = khoNcc.LayTheoId(1);
        Assert.NotNull(nccTaiLai);
        Assert.Equal(congNoBanDau + 1_160_000m, nccTaiLai.CongNoHienTai);

        Assert.True(trucSuKien.SuKienTonKhoThayDoi.Count >= 2);
    }

    [Fact]
    public void IT03_DuyetPhieuXuatHuyLoHetHan_DanhDauDaHuyVaChanPhanBoFefo()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoThuoc = new KhoThuocSql(nhaMay);
        var khoLoThuoc = new KhoLoThuocSql(nhaMay);
        var khoXuatHuy = new KhoPhieuXuatHuySql(nhaMay);
        var trucSuKien = new TrucSuKienGhiNhan();
        var nguCanh = new NguCanhNguoiDungKiemThu();
        nguCanh.DatNguoiDungHienTai(1, "admin", "Nguyễn Quản Trị", VaiTroNguoiDung.QuanTriVien);

        using var donViCongViec = new DonViCongViecSql(nhaMay);
        var dichVuXuatHuy = new DichVuXuatHuy(khoXuatHuy, khoLoThuoc, khoThuoc, donViCongViec, nguCanh, trucSuKien);
        var dichVuKho = new DichVuKho(khoThuoc, khoLoThuoc, new BoPhanBoFefo(), trucSuKien);

        // Act 1: QuanTriVien duyệt phiếu xuất hủy #2 (lô hết hạn #103 LC26-EXP-01)
        dichVuXuatHuy.DuyetPhieuXuatHuy(idPhieuXuatHuy: 2, thoiDiemHienTai: NgayThamChieuCoDinh);

        // Assert DB sau duyệt xuất hủy
        PhieuXuatHuy? phieuDaDuyet = khoXuatHuy.LayTheoId(2);
        Assert.NotNull(phieuDaDuyet);
        Assert.Equal(TrangThaiChungTu.HoanTat, phieuDaDuyet.TrangThai);

        LoThuoc? lo103DaHuy = khoLoThuoc.LayTheoId(103);
        Assert.NotNull(lo103DaHuy);
        Assert.Equal(TrangThaiLoThuoc.DaHuy, lo103DaHuy.TrangThai);
        Assert.Equal(0, lo103DaHuy.SoLuongTon);

        // Act 2 & Assert: Thuoc #101 chỉ còn 57 ĐVT ở lô #101; gọi trừ 58 bị chặn (lô #103 DaHuy không được tính)
        donViCongViec.BatDauGiaoDich();
        NgoaiLeKhongDuTonKho ngoaiLe = Assert.Throws<NgoaiLeKhongDuTonKho>(() =>
            dichVuKho.PhanBoVaTruKhoFefo(idThuoc: 101, soLuong: 58, ngayBan: NgayThamChieuCoDinh, donViCongViec: donViCongViec));
        donViCongViec.HoanTacGiaoDich();

        Assert.Equal(57, ngoaiLe.SoLuongKhaDung);
    }

    [Fact]
    public void IT05_DuyetPhieuNhapGapLoiCapNhatCongNoNcc_HoanTacGiaoDichSach()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoThuoc = new KhoThuocSql(nhaMay);
        var khoLoThuoc = new KhoLoThuocSql(nhaMay);
        var khoPhieuNhap = new KhoPhieuNhapSql(nhaMay);
        var khoNccThat = new KhoNhaCungCapSql(nhaMay);
        var khoNccLoi = new KhoNhaCungCapGiaLapLoi(khoNccThat);
        var trucSuKien = new TrucSuKienGhiNhan();
        var nguCanh = new NguCanhNguoiDungKiemThu();
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);

        using var donViCongViec = new DonViCongViecSql(nhaMay);
        var dichVuNhapKho = new DichVuNhapKho(khoPhieuNhap, khoLoThuoc, khoNccLoi, khoThuoc, donViCongViec, nguCanh, trucSuKien);

        // Act: Duyệt phiếu nháp #5 (PN-202612-005) -> lỗi xảy ra sau bước INSERT LoThuoc khi CapNhat công nợ NCC
        decimal congNoBanDau = khoNccThat.LayTheoId(1)!.CongNoHienTai;
        Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
            dichVuNhapKho.DuyetPhieuNhap(idPhieuNhap: 5, thoiDiemHienTai: NgayThamChieuCoDinh));

        // Assert Rollback sạch (kiểm tra ngay DangCoGiaoDich trước khi Dispose UoW)
        Assert.False(donViCongViec.DangCoGiaoDich);

        PhieuNhap? phieu5 = khoPhieuNhap.LayTheoId(5);
        Assert.NotNull(phieu5);
        Assert.Equal(TrangThaiChungTu.Nhap, phieu5.TrangThai);

        IReadOnlyList<LoThuoc> loMoCoi = khoLoThuoc.LayTheoIdPhieuNhap(5);
        Assert.Empty(loMoCoi);

        NhaCungCap? ncc1 = khoNccThat.LayTheoId(1);
        Assert.NotNull(ncc1);
        Assert.Equal(congNoBanDau, ncc1.CongNoHienTai);
        Assert.Empty(trucSuKien.SuKienTonKhoThayDoi);
    }

    [Fact]
    public void IT08_BaoCaoKhoBc01VaBc02_KhopDuLieuMauVaXuatUnicode()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoLoThuoc = new KhoLoThuocSql(nhaMay);
        var khoPhieuNhap = new KhoPhieuNhapSql(nhaMay);
        var khoNcc = new KhoNhaCungCapSql(nhaMay);
        var khoThanhToanCongNo = new KhoPhieuThanhToanCongNoSql(nhaMay);
        var nguCanh = new NguCanhNguoiDungKiemThu();
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);

        var dichVuBaoCao = new DichVuBaoCaoKho(khoLoThuoc, khoPhieuNhap, khoNcc, nguCanh, khoThanhToanCongNo);

        // Act
        KetQuaBaoCaoTonKhoCanHan bc01_30 = dichVuBaoCao.LayBaoCaoTonKhoVaCanHan(NgayThamChieuCoDinh, soNgayCanhBao: 30);
        KetQuaBaoCaoTonKhoCanHan bc01_60 = dichVuBaoCao.LayBaoCaoTonKhoVaCanHan(NgayThamChieuCoDinh, soNgayCanhBao: 60);
        KetQuaBaoCaoTonKhoCanHan bc01_90 = dichVuBaoCao.LayBaoCaoTonKhoVaCanHan(NgayThamChieuCoDinh, soNgayCanhBao: 90);
        KetQuaBaoCaoNhapHangCongNo bc02 = dichVuBaoCao.LayBaoCaoNhapHangVaCongNo(
            tuNgay: new DateTime(2026, 9, 1),
            denNgay: new DateTime(2026, 12, 1, 23, 59, 59));

        // Assert BC01 khớp Seed Data 102 thuốc / 104 lô
        Assert.Equal(104, bc01_30.TongSoLo);
        Assert.Equal(0, bc01_30.SoLoCanHan);
        Assert.Equal(0, bc01_60.SoLoCanHan);
        Assert.Equal(0, bc01_90.SoLoCanHan);
        Assert.Equal(1, bc01_30.SoLoHetHan);
        Assert.Equal(5591, bc01_30.TongDonViTonKho);
        Assert.Equal(392_805_375m, bc01_30.TongGiaTriVonTonKho);

        // Assert BC02 khớp Seed Data (394,273,125 nhập - 35,000,000 đã trả = 359,273,125 công nợ hiện tại)
        Assert.Equal(5, bc02.TongSoPhieuNhapHoanTat);
        Assert.Equal(394_273_125m, bc02.TongTienNhap);
        Assert.Equal(35_000_000m, bc02.TongCongNoDaTraTrongKy);
        Assert.Equal(359_273_125m, bc02.TongCongNoHienTai);

        // Assert xuất file Excel & PDF sạch dấu tiếng Việt không lỗi
        string thuMucTam = Path.Combine(Path.GetTempPath(), $"PharmacyIT08_{Guid.NewGuid():N}");
        Directory.CreateDirectory(thuMucTam);
        string duongDanXlsx = Path.Combine(thuMucTam, "BC01_Test.xlsx");
        string duongDanPdf = Path.Combine(thuMucTam, "BC01_Test.pdf");

        try
        {
            var yeuCauXuat = new YeuCauXuatBaoCao(
                TieuDeBaoCao: "Báo cáo Tồn kho",
                PhuDe: "Ngày mốc: 01/12/2026",
                ThoiDiemTao: NgayThamChieuCoDinh,
                NguoiTao: "Trần Thủ Kho (kho01)",
                TieuDeCot: ["Mã thuốc", "Tên thuốc", "Số lô", "HSD", "Tồn", "Giá vốn"],
                CacDong: bc01_30.DanhSachMuc.Select(muc => (IReadOnlyList<string>)
                [
                    muc.Dong.MaThuoc,
                    muc.Dong.TenThuoc,
                    muc.Dong.SoLo,
                    muc.Dong.HanSuDung.ToString("dd/MM/yyyy"),
                    muc.Dong.SoLuongTon.ToString(),
                    muc.Dong.GiaVonLichSu.ToString("#,##0")
                ]).ToList(),
                TongHopSoLieu: new Dictionary<string, string>
                {
                    ["Tổng tồn"] = "5,591 ĐVT",
                    ["Tổng giá trị vốn"] = "392,805,375 VNĐ"
                });

            new BoXuatExcel().XuatBaoCao(yeuCauXuat, duongDanXlsx);
            new BoXuatPdf().XuatBaoCao(yeuCauXuat, duongDanPdf);

            Assert.True(File.Exists(duongDanXlsx) && new FileInfo(duongDanXlsx).Length > 0);
            Assert.True(File.Exists(duongDanPdf) && new FileInfo(duongDanPdf).Length > 0);
            byte[] xlsxBytes = File.ReadAllBytes(duongDanXlsx);
            byte[] pdfBytes = File.ReadAllBytes(duongDanPdf);
            Assert.True(xlsxBytes.Length > 100 && xlsxBytes[0] == (byte)'P' && xlsxBytes[1] == (byte)'K');
            Assert.True(pdfBytes.Length > 100 && pdfBytes[0] == (byte)'%' && pdfBytes[1] == (byte)'P' && pdfBytes[2] == (byte)'D' && pdfBytes[3] == (byte)'F' && pdfBytes[4] == (byte)'-');
        }
        finally
        {
            if (Directory.Exists(thuMucTam))
            {
                Directory.Delete(thuMucTam, recursive: true);
            }
        }
    }

    [Fact]
    public void IT09_GoiTrucTiepDichVuKhongDuVaiTro_NemNgoaiLeKhongCoQuyenVaKhongDoiDb()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoThuoc = new KhoThuocSql(nhaMay);
        var khoLoThuoc = new KhoLoThuocSql(nhaMay);
        var khoPhieuNhap = new KhoPhieuNhapSql(nhaMay);
        var khoNcc = new KhoNhaCungCapSql(nhaMay);
        var khoXuatHuy = new KhoPhieuXuatHuySql(nhaMay);
        var trucSuKien = new TrucSuKienGhiNhan();
        var nguCanh = new NguCanhNguoiDungKiemThu();

        using var donViCongViec = new DonViCongViecSql(nhaMay);
        var dichVuNhapKho = new DichVuNhapKho(khoPhieuNhap, khoLoThuoc, khoNcc, khoThuoc, donViCongViec, nguCanh, trucSuKien);
        var dichVuXuatHuy = new DichVuXuatHuy(khoXuatHuy, khoLoThuoc, khoThuoc, donViCongViec, nguCanh, trucSuKien);

        // Act 1: DuocSi (banhang01) gọi thẳng Service nhập kho & xuất hủy
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Lê Dược Sĩ", VaiTroNguoiDung.DuocSi);
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVuNhapKho.DuyetPhieuNhap(5, NgayThamChieuCoDinh));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVuXuatHuy.DuyetPhieuXuatHuy(2, NgayThamChieuCoDinh));

        // Act 2: ThuKho (kho01) cố duyệt xuất hủy (BR04 chỉ QuanTriVien được duyệt)
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVuXuatHuy.DuyetPhieuXuatHuy(2, NgayThamChieuCoDinh));

        // Assert: Cả hai chứng từ nháp trong SQL hoàn toàn không bị thay đổi
        PhieuNhap? phieu5 = khoPhieuNhap.LayTheoId(5);
        PhieuXuatHuy? phieuXuatHuy2 = khoXuatHuy.LayTheoId(2);
        Assert.NotNull(phieu5);
        Assert.NotNull(phieuXuatHuy2);
        Assert.Equal(TrangThaiChungTu.Nhap, phieu5.TrangThai);
        Assert.Equal(TrangThaiChungTu.Nhap, phieuXuatHuy2.TrangThai);
    }

    [Fact]
    public void IT11_ThanhToanCongNoNcc_CommitHuyVaRollbackGiaLapLoi_BaoToanCongNoNcc()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoNcc = new KhoNhaCungCapSql(nhaMay);
        var khoThanhToan = new KhoPhieuThanhToanCongNoSql(nhaMay);
        var nguCanh = new NguCanhNguoiDungKiemThu();

        using var donViCongViec = new DonViCongViecSql(nhaMay);
        var dichVu = new DichVuCongNoNcc(khoThanhToan, khoNcc, donViCongViec, nguCanh);

        // Act 1: DuocSi gọi thẳng Service -> bị chặn RBAC
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Lê Dược Sĩ", VaiTroNguoiDung.DuocSi);
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVu.ThanhToanCongNoNcc("PCN-IT11-DENY", 1, 500_000m, ngayThanhToan: NgayThamChieuCoDinh));

        // Act 2: ThuKho thanh toán 3,375,500đ cho NCC01 (nợ 77,375,500 -> còn 74,000,000)
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);
        PhieuThanhToanCongNo phieuDaTao = dichVu.ThanhToanCongNoNcc(
            maPhieuThanhToan: "PCN-IT11-01",
            idNhaCungCap: 1,
            soTienThanhToan: 3_375_500m,
            phuongThucThanhToan: PhuongThucThanhToan.ChuyenKhoan,
            soChungTuThamChieu: "UNC-IT11-01",
            ghiChu: "Thanh toán kiểm thử IT11",
            ngayThanhToan: NgayThamChieuCoDinh);

        Assert.Equal(TrangThaiChungTu.HoanTat, phieuDaTao.TrangThai);
        Assert.Equal(74_000_000m, khoNcc.LayTheoId(1)!.CongNoHienTai);

        // Act 3: QuanTriVien hủy phiếu chi trong vòng 24h -> hoàn lại đúng 77,375,500đ
        nguCanh.DatNguoiDungHienTai(1, "admin", "Nguyễn Quản Trị", VaiTroNguoiDung.QuanTriVien);
        PhieuThanhToanCongNo phieuDaHuy = dichVu.HuyPhieuThanhToan(phieuDaTao.Id, "Hủy kiểm thử IT11", NgayThamChieuCoDinh.AddHours(2));
        Assert.Equal(TrangThaiChungTu.DaHuy, phieuDaHuy.TrangThai);
        Assert.Equal(77_375_500m, khoNcc.LayTheoId(1)!.CongNoHienTai);

        // Act 4: Tiêm lỗi sau khi INSERT PhieuThanhToanCongNo -> Rollback sạch 100% (0 phiếu rác, giữ nguyên nợ)
        var dichVuLoi = new DichVuCongNoNcc(khoThanhToan, new KhoNhaCungCapGiaLapLoi(khoNcc), donViCongViec, nguCanh);
        Assert.Throws<NgoaiLeTruyCapDuLieu>(() =>
            dichVuLoi.ThanhToanCongNoNcc("PCN-IT11-FAULT", 1, 1_000_000m, ngayThanhToan: NgayThamChieuCoDinh));

        Assert.False(donViCongViec.DangCoGiaoDich);
        Assert.Null(khoThanhToan.LayTheoMa("PCN-IT11-FAULT"));
        Assert.Equal(77_375_500m, khoNcc.LayTheoId(1)!.CongNoHienTai);
    }

    [Fact]
    public void IT12_Bc02CoThanhToanCongNoVaDanhDauLoHetHan_KhopDuLieuMauVaLuuTrangThaiHetHan()
    {
        // Arrange
        TroGiupTichHopSql.KhoiTaoLaiDuLieuMau();
        NhaMayKetNoiSql nhaMay = TroGiupTichHopSql.TaoNhaMayKetNoi();
        var khoThuoc = new KhoThuocSql(nhaMay);
        var khoLoThuoc = new KhoLoThuocSql(nhaMay);
        var khoPhieuNhap = new KhoPhieuNhapSql(nhaMay);
        var khoNcc = new KhoNhaCungCapSql(nhaMay);
        var khoThanhToanCongNo = new KhoPhieuThanhToanCongNoSql(nhaMay);
        var trucSuKien = new TrucSuKienGhiNhan();
        var nguCanh = new NguCanhNguoiDungKiemThu();
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Trần Thủ Kho", VaiTroNguoiDung.ThuKho);

        using var donViCongViec = new DonViCongViecSql(nhaMay);
        var dichVuBaoCao = new DichVuBaoCaoKho(khoLoThuoc, khoPhieuNhap, khoNcc, nguCanh, khoThanhToanCongNo);
        var dichVuLoThuoc = new DichVuLoThuoc(khoLoThuoc, khoThuoc, donViCongViec, nguCanh, trucSuKien);

        // Act 1: Kiểm chứng BC02 từng NCC khớp Seed Data (35M đã trả, 359.273125M nợ hiện tại)
        KetQuaBaoCaoNhapHangCongNo bc02 = dichVuBaoCao.LayBaoCaoNhapHangVaCongNo(
            tuNgay: new DateTime(2026, 9, 1),
            denNgay: new DateTime(2026, 12, 1, 23, 59, 59));

        TomTatCongNoNcc ncc1 = Assert.Single(bc02.TomTatNhaCungCap, nhaCungCap => nhaCungCap.MaNhaCungCap == "NCC01");
        Assert.Equal(97_375_500m, ncc1.TongTienNhapTrongKy);
        Assert.Equal(20_000_000m, ncc1.TongDaThanhToanTrongKy); // PCNCC-202611-002 (5M) đã DaHuy không được tính
        Assert.Equal(77_375_500m, ncc1.CongNoHienTai);

        TomTatCongNoNcc ncc4 = Assert.Single(bc02.TomTatNhaCungCap, nhaCungCap => nhaCungCap.MaNhaCungCap == "NCC04");
        Assert.Equal(106_926_000m, ncc4.TongTienNhapTrongKy);
        Assert.Equal(0m, ncc4.TongDaThanhToanTrongKy);
        Assert.Equal(106_926_000m, ncc4.CongNoHienTai);

        // Act 2: Kiểm chứng quản lý lô & quét lô hết hạn tại ngày 2026-12-20 (lô #103 LC26-EXP-01 HSD 2026-11-15 phải chuyển HetHan)
        DateTime ngayQuet = new(2026, 12, 20);
        KetQuaQuanLyLoThuoc truocKhiQuet = dichVuLoThuoc.TimKiemLo(ngayQuet, soNgayCanhBao: 30, tuKhoa: "LC26-EXP-01");
        MucQuanLyLoThuoc lo103Truoc = Assert.Single(truocKhiQuet.DanhSachMuc);
        Assert.Equal(TrangThaiLoThuoc.DangBan, lo103Truoc.Dong.TrangThai);
        Assert.Equal("PN-202609-001", lo103Truoc.Dong.MaPhieuNhap);

        int soLoHetHan = dichVuLoThuoc.DanhDauCacLoHetHan(ngayQuet, ngayQuet);
        Assert.Equal(1, soLoHetHan);
        Assert.Equal(TrangThaiLoThuoc.HetHan, khoLoThuoc.LayTheoId(103)!.TrangThai);
        Assert.Single(trucSuKien.SuKienTonKhoThayDoi);
    }
}
