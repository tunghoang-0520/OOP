using Moq;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;
using NhaThuoc.KhoThuoc.DichVu;

namespace NhaThuoc.KiemThuDonVi.KhoThuoc;

public sealed class KiemThuThanhToanCongNoVaLoThuoc
{
    private static readonly DateTime NgayCoDinh = new(2026, 12, 1, 10, 0, 0);

    private static INguoiDungHienTai TaoNguCanhNguoiDung(int idNguoiDung, string tenDangNhap, VaiTroNguoiDung vaiTro)
    {
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(idNguoiDung, tenDangNhap, $"User {tenDangNhap}", vaiTro);
        return nguCanh;
    }

    private sealed class ChungTuHoaDonGia : ChungTuCoSo
    {
        private readonly decimal _tongTien;
        private readonly int _soDong;

        public ChungTuHoaDonGia(
            string maHoaDon,
            DateTime ngayLap,
            int idNguoiLap,
            decimal tongTien,
            int soDong,
            TrangThaiChungTu trangThai = TrangThaiChungTu.HoanTat)
            : base(maHoaDon, ngayLap, idNguoiLap, trangThai)
        {
            _tongTien = tongTien;
            _soDong = soDong;
        }

        public override string MaLoaiChungTu => "HD";

        public override decimal TinhTongTien() => _tongTien;

        public override void KiemTraBatBienNghiepVu()
        {
            if (_tongTien <= 0m || _soDong <= 0)
            {
                throw new NgoaiLeQuyTacNghiepVu("Chứng từ Stub hóa đơn không hợp lệ.");
            }
        }

        public override TomTatSoCaiChungTu LayTomTatSoCai() =>
            new(MaLoaiChungTu, MaChungTu, NgayLap, TrangThai, _tongTien, _soDong, "Stub Invoice TV2");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50000)]
    public void UT25_ThanhToanCongNoNcc_KhiSoTienKhongDuong_PhaiNemNgoaiLeDuLieu(decimal soTienKhongHopLe)
    {
        // Arrange (BR13: số tiền thanh toán phải > 0)
        var khoPhieuThanhToan = new Mock<IKhoPhieuThanhToanCongNo>(MockBehavior.Strict);
        var khoNcc = new Mock<IKhoNhaCungCap>(MockBehavior.Strict);
        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        INguoiDungHienTai nguCanh = TaoNguCanhNguoiDung(2, "kho01", VaiTroNguoiDung.ThuKho);

        khoPhieuThanhToan.Setup(kho => kho.LayTheoMa("PCN-BAD-01", null)).Returns((PhieuThanhToanCongNo?)null);

        var dichVu = new DichVuCongNoNcc(khoPhieuThanhToan.Object, khoNcc.Object, donViCongViec.Object, nguCanh);

        // Act & Assert
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            dichVu.ThanhToanCongNoNcc("PCN-BAD-01", idNhaCungCap: 1, soTienThanhToan: soTienKhongHopLe, ngayThanhToan: NgayCoDinh));
        donViCongViec.Verify(donVi => donVi.BatDauGiaoDich(), Times.Never);
    }

    [Fact]
    public void UT25_ThanhToanCongNoNcc_BienBangCongNoVaVuotCongNo_PhaiThucThiBr13()
    {
        // Arrange (BVA: CongNoHienTai + 1 bị chặn + Rollback; == CongNoHienTai thành công)
        var nhaCungCap = new NhaCungCap("NCC01", "DHG Pharma", congNoHienTai: 1_500_000m, id: 1);
        var khoPhieuThanhToan = new Mock<IKhoPhieuThanhToanCongNo>(MockBehavior.Strict);
        var khoNcc = new Mock<IKhoNhaCungCap>(MockBehavior.Strict);
        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        INguoiDungHienTai nguCanh = TaoNguCanhNguoiDung(2, "kho01", VaiTroNguoiDung.ThuKho);

        donViCongViec.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViec.Setup(donVi => donVi.XacNhanGiaoDich());
        donViCongViec.Setup(donVi => donVi.HoanTacGiaoDich());
        khoPhieuThanhToan.Setup(kho => kho.LayTheoMa(It.IsAny<string>(), null)).Returns((PhieuThanhToanCongNo?)null);
        khoNcc.Setup(kho => kho.LayTheoId(1, donViCongViec.Object)).Returns(nhaCungCap);
        khoPhieuThanhToan.Setup(kho => kho.Them(It.IsAny<PhieuThanhToanCongNo>(), donViCongViec.Object))
            .Callback<PhieuThanhToanCongNo, IDonViCongViec?>((phieu, _) => phieu.GanId(10))
            .Returns(10);
        khoNcc.Setup(kho => kho.CapNhat(nhaCungCap, donViCongViec.Object));

        var dichVu = new DichVuCongNoNcc(khoPhieuThanhToan.Object, khoNcc.Object, donViCongViec.Object, nguCanh);

        // Act 1 & Assert: vượt công nợ 1 đồng -> NgoaiLeQuyTacNghiepVu (BR13) + Rollback
        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            dichVu.ThanhToanCongNoNcc("PCN-OVER", idNhaCungCap: 1, soTienThanhToan: 1_500_001m, ngayThanhToan: NgayCoDinh));
        Assert.Contains("BR13", ngoaiLe.Message);
        Assert.Equal(1_500_000m, nhaCungCap.CongNoHienTai);
        donViCongViec.Verify(donVi => donVi.HoanTacGiaoDich(), Times.Once);

        // Act 2 & Assert: trả đúng bằng công nợ (1_500_000m) -> HoanTat & công nợ về 0
        PhieuThanhToanCongNo ketQua = dichVu.ThanhToanCongNoNcc(
            "PCN-EXACT",
            idNhaCungCap: 1,
            soTienThanhToan: 1_500_000m,
            phuongThucThanhToan: PhuongThucThanhToan.ChuyenKhoan,
            soChungTuThamChieu: "UNC-001",
            ngayThanhToan: NgayCoDinh);

        Assert.Equal(TrangThaiChungTu.HoanTat, ketQua.TrangThai);
        Assert.Equal(1_500_000m, ketQua.TinhTongTien());
        Assert.Equal(0m, nhaCungCap.CongNoHienTai);
        donViCongViec.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);
    }

    [Fact]
    public void UT26_HuyPhieuThanhToan_PhaiThucThiRbacAdminGioiHan24GioVaHoanCongNo()
    {
        // Arrange
        var nhaCungCap = new NhaCungCap("NCC01", "DHG Pharma", congNoHienTai: 5_000_000m, id: 1);
        var phieuThanhToan = new PhieuThanhToanCongNo(
            maPhieuThanhToan: "PCN-UT26",
            ngayThanhToan: NgayCoDinh,
            idNhaCungCap: 1,
            idNguoiLap: 2,
            soTienThanhToan: 2_000_000m,
            phuongThucThanhToan: PhuongThucThanhToan.ChuyenKhoan,
            trangThai: TrangThaiChungTu.HoanTat,
            id: 50);

        var khoPhieuThanhToan = new Mock<IKhoPhieuThanhToanCongNo>(MockBehavior.Strict);
        var khoNcc = new Mock<IKhoNhaCungCap>(MockBehavior.Strict);
        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        var nguCanh = new NguCanhNguoiDungHienTai();

        donViCongViec.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViec.Setup(donVi => donVi.XacNhanGiaoDich());
        donViCongViec.Setup(donVi => donVi.HoanTacGiaoDich());
        khoPhieuThanhToan.Setup(kho => kho.LayTheoId(50, donViCongViec.Object)).Returns(phieuThanhToan);
        khoPhieuThanhToan.Setup(kho => kho.CapNhat(phieuThanhToan, donViCongViec.Object));
        khoNcc.Setup(kho => kho.LayTheoId(1, donViCongViec.Object)).Returns(nhaCungCap);
        khoNcc.Setup(kho => kho.CapNhat(nhaCungCap, donViCongViec.Object));

        var dichVu = new DichVuCongNoNcc(khoPhieuThanhToan.Object, khoNcc.Object, donViCongViec.Object, nguCanh);

        // Act 1: ThuKho không được hủy phiếu chi hoàn tất
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Thủ kho", VaiTroNguoiDung.ThuKho);
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVu.HuyPhieuThanhToan(50, "Thử hủy trái quyền", NgayCoDinh.AddHours(1)));

        // Act 2: QuanTriVien hủy quá 24h01m -> NgoaiLeQuyTacNghiepVu (BR13) + Rollback
        nguCanh.DatNguoiDungHienTai(1, "admin", "Quản trị viên", VaiTroNguoiDung.QuanTriVien);
        NgoaiLeQuyTacNghiepVu ngoaiLeQuaHan = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            dichVu.HuyPhieuThanhToan(50, "Quá hạn", NgayCoDinh.AddHours(24).AddMinutes(1)));
        Assert.Contains("BR13", ngoaiLeQuaHan.Message);
        Assert.Equal(TrangThaiChungTu.HoanTat, phieuThanhToan.TrangThai);

        // Act 3: QuanTriVien hủy đúng biên 24h00m -> DaHuy & công nợ hoàn lại 7_000_000m
        PhieuThanhToanCongNo phieuDaHuy = dichVu.HuyPhieuThanhToan(50, "Sai số tài khoản", NgayCoDinh.AddHours(24));
        Assert.Equal(TrangThaiChungTu.DaHuy, phieuDaHuy.TrangThai);
        Assert.Equal(7_000_000m, nhaCungCap.CongNoHienTai);

        // Act 4: Hủy lần 2 -> NgoaiLeChuyenTrangThaiKhongHopLe
        Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() =>
            dichVu.HuyPhieuThanhToan(50, "Hủy lặp", NgayCoDinh.AddHours(24)));
    }

    [Fact]
    public void UT27_DanhDauCacLoHetHan_PhaiChuyenTrangThaiLoHetHanPhatSuKienVaKiemTraRbac()
    {
        // Arrange
        DateTime ngayThamChieu = new(2026, 12, 1);
        var thuoc = new Thuoc("TH003", "Aspirin 81mg", "Aspirin", "Hộp", 35_000m, dinhMucTonToiThieu: 25, id: 3);
        var loHetHan = new LoThuoc(
            idThuoc: 3,
            idPhieuNhap: 1,
            soLo: "LOT-AS-EXP",
            ngaySanXuat: new DateTime(2025, 11, 1),
            hanSuDung: new DateTime(2026, 12, 1), // == ngayThamChieu => đã hết hạn
            soLuongNhapBanDau: 40,
            soLuongTon: 15,
            giaVonLichSu: 22_000m,
            trangThai: TrangThaiLoThuoc.DangBan,
            id: 3);
        var loHopLe = new LoThuoc(
            idThuoc: 3,
            idPhieuNhap: 7,
            soLo: "LOT-AS-OK",
            ngaySanXuat: new DateTime(2026, 8, 1),
            hanSuDung: new DateTime(2028, 2, 28),
            soLuongNhapBanDau: 15,
            soLuongTon: 15,
            giaVonLichSu: 23_000m,
            trangThai: TrangThaiLoThuoc.DangBan,
            id: 20);

        var khoLoThuoc = new Mock<IKhoLoThuoc>(MockBehavior.Strict);
        var khoThuoc = new Mock<IKhoThuoc>(MockBehavior.Strict);
        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        var trucSuKien = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        var nguCanh = new NguCanhNguoiDungHienTai();

        donViCongViec.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViec.Setup(donVi => donVi.XacNhanGiaoDich());
        khoLoThuoc.Setup(kho => kho.LayCacLoDangBanDaHetHan(ngayThamChieu, donViCongViec.Object)).Returns([loHetHan]);
        khoLoThuoc.Setup(kho => kho.CapNhat(loHetHan, donViCongViec.Object));
        khoThuoc.Setup(kho => kho.LayTheoId(3, null)).Returns(thuoc);
        khoLoThuoc.Setup(kho => kho.LayCacLoDuocPhepBanTheoThuoc(3, ngayThamChieu, null)).Returns([loHopLe]);
        trucSuKien.Setup(truc => truc.PhatSuKien(It.IsAny<SuKienTonKhoThayDoi>()));

        var dichVu = new DichVuLoThuoc(khoLoThuoc.Object, khoThuoc.Object, donViCongViec.Object, nguCanh, trucSuKien.Object);

        // Act 1: DuocSi bị chặn RBAC khi quét cập nhật trạng thái lô
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Dược sĩ", VaiTroNguoiDung.DuocSi);
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVu.DanhDauCacLoHetHan(ngayThamChieu));

        // Act 2: ThuKho chạy quét -> lô #3 chuyển HetHan, phát SuKienTonKhoThayDoi tồn còn 15
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Thủ kho", VaiTroNguoiDung.ThuKho);
        int soLoCapNhat = dichVu.DanhDauCacLoHetHan(ngayThamChieu, ngayThamChieu);

        Assert.Equal(1, soLoCapNhat);
        Assert.Equal(TrangThaiLoThuoc.HetHan, loHetHan.TrangThai);
        trucSuKien.Verify(truc => truc.PhatSuKien(It.Is<SuKienTonKhoThayDoi>(suKien =>
            suKien.IdThuoc == 3
            && suKien.SoLuongTonHienTai == 15
            && suKien.HanSuDungGanNhat == new DateTime(2028, 2, 28))), Times.Once);
    }

    [Fact]
    public void UT28_BoKiemToanChungTu_VoiPhieuThanhToanPhieuNhapVaHoaDon_PhaiHoTroLspLienPhanHe()
    {
        // Arrange (Cross-Module LSP: PhieuThanhToanCongNo TV1 + PhieuNhap TV1 + ChungTuHoaDonGia qua ChungTuCoSo)
        var phieuThanhToan = new PhieuThanhToanCongNo(
            maPhieuThanhToan: "PCN-LSP-01",
            ngayThanhToan: NgayCoDinh,
            idNhaCungCap: 1,
            idNguoiLap: 2,
            soTienThanhToan: 2_500_000m,
            trangThai: TrangThaiChungTu.Nhap,
            id: 1);
        phieuThanhToan.HoanTat(congNoNccHienTai: 5_000_000m, thoiDiemHienTai: NgayCoDinh);

        var phieuNhap = new PhieuNhap("PN-LSP-01", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2, id: 2);
        phieuNhap.ThemDongChiTiet(1, "LOT-LSP", NgayCoDinh.AddMonths(-2), NgayCoDinh.AddYears(1), 10, 50_000m, NgayCoDinh);
        phieuNhap.DuyetPhieu(NgayCoDinh); // 500,000 VNĐ

        var hoaDonGia = new ChungTuHoaDonGia(
            maHoaDon: "HD-LSP-01",
            ngayLap: NgayCoDinh,
            idNguoiLap: 3,
            tongTien: 130_000m,
            soDong: 1,
            trangThai: TrangThaiChungTu.HoanTat); // 130,000 VNĐ

        var boKiemToan = new BoKiemToanChungTu();

        // Act
        BaoCaoKiemToanChungTu baoCao = boKiemToan.TaoTomTatKiemToan([phieuThanhToan, phieuNhap, hoaDonGia]);

        // Assert
        Assert.Equal(3, baoCao.TongSoChungTu);
        Assert.Equal(3, baoCao.SoHoanTat);
        Assert.Equal(3_130_000m, baoCao.TongTienHoanTat);
        Assert.Equal(2_500_000m, Assert.Single(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "PCN").TongTien);
        Assert.Equal(500_000m, Assert.Single(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "PN").TongTien);
        Assert.Equal(130_000m, Assert.Single(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "HD").TongTien);
    }

    [Fact]
    public void UT36_DichVuXuatHuy_DanhGiaKiemKeKho_VaVongDoiThuoc_ThucThiChenhLechVaRbac()
    {
        // Arrange 1 — Kiểm kê tồn kho 4 lô (BFD 3.3): khớp, thiếu 4 hộp, hết hạn, thừa 2 hộp
        DateTime ngayThamChieu = new(2026, 12, 1);

        var cacDongTonKho = new List<DongBaoCaoLoTonKho>
        {
            new(11, 1, "TH001", "Panadol Extra", "Paracetamol", "Hộp", "LOT-MATCH", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 50, 20, 45_000m, 65_000m, TrangThaiLoThuoc.DangBan, 20),
            new(12, 1, "TH001", "Panadol Extra", "Paracetamol", "Hộp", "LOT-SHORT", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 50, 15, 50_000m, 65_000m, TrangThaiLoThuoc.DangBan, 20),
            new(13, 2, "TH002", "Efferalgan", "Paracetamol", "Hộp", "LOT-EXP", new DateTime(2025, 1, 1), new DateTime(2026, 12, 1), 30, 10, 40_000m, 70_000m, TrangThaiLoThuoc.DangBan, 15),
            new(14, 2, "TH002", "Efferalgan", "Paracetamol", "Hộp", "LOT-SURP", new DateTime(2026, 1, 1), new DateTime(2027, 6, 1), 30, 5, 42_000m, 70_000m, TrangThaiLoThuoc.DangBan, 15)
        };

        var khoPhieuXuatHuy = new Mock<IKhoPhieuXuatHuy>(MockBehavior.Strict);
        var khoLoThuoc = new Mock<IKhoLoThuoc>(MockBehavior.Strict);
        khoLoThuoc.Setup(kho => kho.LayDongBaoCaoTonKho(null, null, null)).Returns(cacDongTonKho);

        var khoThuoc = new Mock<IKhoThuoc>(MockBehavior.Strict);
        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        var trucSuKien = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        var nguCanh = new NguCanhNguoiDungHienTai();

        var dichVuXuatHuy = new DichVuXuatHuy(khoPhieuXuatHuy.Object, khoLoThuoc.Object, khoThuoc.Object, donViCongViec.Object, nguCanh, trucSuKien.Object);

        // Act & Assert 1 — RBAC: DuocSi bị chặn kiểm kê kho
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Dược sĩ", VaiTroNguoiDung.DuocSi);
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVuXuatHuy.DanhGiaKiemKeKho([new DongNhapKiemKeKho(11, 20)], ngayThamChieu));

        // Act & Assert 2 — Validation biên: SL thực tế âm & trùng IdLoThuoc bị chặn
        nguCanh.DatNguoiDungHienTai(2, "kho01", "Thủ kho", VaiTroNguoiDung.ThuKho);
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            dichVuXuatHuy.DanhGiaKiemKeKho([new DongNhapKiemKeKho(11, -1)], ngayThamChieu));
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            dichVuXuatHuy.DanhGiaKiemKeKho([new DongNhapKiemKeKho(11, 20), new DongNhapKiemKeKho(11, 19)], ngayThamChieu));

        // Act & Assert 3 — Kết quả kiểm kê chính xác theo từng lô & tổng giá trị thiệt hại (thiếu 200k + hết hạn 400k = 600k)
        KetQuaDanhGiaKiemKe danhGia = dichVuXuatHuy.DanhGiaKiemKeKho(
        [
            new DongNhapKiemKeKho(11, 20, "Khớp sổ sách"),
            new DongNhapKiemKeKho(12, 11, "Vỡ 4 hộp khi vận chuyển"),
            new DongNhapKiemKeKho(13, 10, "Hết hạn 01/12/2026"),
            new DongNhapKiemKeKho(14, 7, "Kiểm dư 2 hộp")
        ], ngayThamChieu);

        Assert.Equal(4, danhGia.TongSoLoKiemKe);
        Assert.Equal(1, danhGia.SoLoKhopSoSach);
        Assert.Equal(1, danhGia.SoLoThieuHut);
        Assert.Equal(1, danhGia.SoLoThua);
        Assert.Equal(1, danhGia.SoLoHetHan);
        Assert.Equal(4, danhGia.TongDonViThieuHut);
        Assert.Equal(600_000m, danhGia.TongGiaTriThietHaiThieu); // 4 * 50,000 + 10 * 40,000

        MucChenhLechKiemKe mucThieu = Assert.Single(danhGia.DanhSachMuc, muc => muc.IdLoThuoc == 12);
        Assert.Equal(-4, mucThieu.SoLuongChenhLech);
        Assert.Equal(4, mucThieu.SoLuongDeXuatXuatHuy);
        Assert.Equal(200_000m, mucThieu.GiaTriThietHaiThieu);

        MucChenhLechKiemKe mucHetHan = Assert.Single(danhGia.DanhSachMuc, muc => muc.IdLoThuoc == 13);
        Assert.True(mucHetHan.DaHetHan);
        Assert.Equal(10, mucHetHan.SoLuongDeXuatXuatHuy);
        Assert.Equal(400_000m, mucHetHan.GiaTriThietHaiThieu);

        // Arrange & Act 4 — Thuoc entity invariants
        var thuoc = new Thuoc("TH099", "Paracetamol 500mg", "Paracetamol", "Hộp", 65_000m, dinhMucTonToiThieu: 20, dangHoatDong: true, id: 99);
        thuoc.CapNhatThongTin("Paracetamol Extra 500mg", "Paracetamol + Caffeine", "Hộp", ngayThamChieu);
        thuoc.DoiGiaNiemYet(75_000m, ngayThamChieu);
        thuoc.CapNhatDinhMucTonToiThieu(30, ngayThamChieu);
        Assert.Equal("Paracetamol Extra 500mg", thuoc.TenThuoc);
        Assert.Equal(75_000m, thuoc.GiaNiemYet);
        Assert.Equal(30, thuoc.DinhMucTonToiThieu);

        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            thuoc.CapNhatThongTin("   ", "Paracetamol", "Hộp", ngayThamChieu));
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            thuoc.DoiGiaNiemYet(-1m, ngayThamChieu));
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            thuoc.CapNhatDinhMucTonToiThieu(-5, ngayThamChieu));

        thuoc.VoHieuHoa(ngayThamChieu);
        Assert.False(thuoc.DangHoatDong);
        thuoc.KichHoat(ngayThamChieu);
        Assert.True(thuoc.DangHoatDong);
    }

    [Fact]
    public void PhieuXuatHuy_DuyetPhieu_PhaiChanNguoiLapTuDuyet()
    {
        // Arrange
        var phieu = new PhieuXuatHuy("PXH-BR04", NgayCoDinh, idNguoiLap: 2, lyDoXuatHuy: "Expired batch");
        phieu.ThemDongChiTiet(idLoThuoc: 1, soLuongXuatHuy: 5, giaVonLichSu: 20_000m, thoiDiemHienTai: NgayCoDinh);

        // Act & Assert: người lập không được tự duyệt (BR04)
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            phieu.DuyetPhieu(idNguoiDuyet: 2, thoiDiemHienTai: NgayCoDinh.AddMinutes(5)));
        Assert.Equal(TrangThaiChungTu.Nhap, phieu.TrangThai);

        // Act & Assert: người duyệt khác có thể duyệt phiếu
        phieu.DuyetPhieu(idNguoiDuyet: 1, thoiDiemHienTai: NgayCoDinh.AddMinutes(10));
        Assert.Equal(TrangThaiChungTu.HoanTat, phieu.TrangThai);
        Assert.Equal(1, phieu.IdNguoiDuyet);
    }

    [Fact]
    public void DuyetPhieuXuatHuy_TuPhieuDoiTraHangLoi_PhaiDuyetMaKhongTruTonLo()
    {
        // Arrange: lô đã hết tồn (SoLuongTon == 0) vì hàng lỗi đổi trả KHÔNG hoàn tồn về kho
        var loHetTon = new LoThuoc(
            idThuoc: 1,
            idPhieuNhap: 10,
            soLo: "LOT-RT-01",
            ngaySanXuat: NgayCoDinh.AddMonths(-6),
            hanSuDung: NgayCoDinh.AddMonths(6),
            soLuongNhapBanDau: 10,
            soLuongTon: 0,
            giaVonLichSu: 25_000m,
            trangThai: TrangThaiLoThuoc.HetTon,
            id: 77);

        var phieuXuatHuy = new PhieuXuatHuy(
            maPhieuXuatHuy: "PXH-RT-DT-20261201-01",
            ngayLap: NgayCoDinh,
            idNguoiLap: 2,
            lyDoXuatHuy: "Hàng lỗi từ phiếu đổi trả",
            trangThai: TrangThaiChungTu.Nhap,
            id: 99);
        phieuXuatHuy.ThemDongChiTiet(idLoThuoc: 77, soLuongXuatHuy: 2, giaVonLichSu: 25_000m, thoiDiemHienTai: NgayCoDinh);

        var khoPhieuXuatHuy = new Mock<IKhoPhieuXuatHuy>(MockBehavior.Strict);
        var khoLoThuoc = new Mock<IKhoLoThuoc>(MockBehavior.Strict);
        var khoThuoc = new Mock<IKhoThuoc>(MockBehavior.Strict);
        var donViCongViec = new Mock<IDonViCongViec>(MockBehavior.Strict);
        var trucSuKien = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);
        INguoiDungHienTai nguCanhAdmin = TaoNguCanhNguoiDung(1, "admin", VaiTroNguoiDung.QuanTriVien);

        donViCongViec.Setup(donVi => donVi.BatDauGiaoDich());
        donViCongViec.Setup(donVi => donVi.XacNhanGiaoDich());
        khoPhieuXuatHuy.Setup(kho => kho.LayTheoId(99, donViCongViec.Object)).Returns(phieuXuatHuy);
        khoLoThuoc.Setup(kho => kho.LayTheoId(77, donViCongViec.Object)).Returns(loHetTon);
        khoPhieuXuatHuy.Setup(kho => kho.CapNhat(phieuXuatHuy, donViCongViec.Object));

        var dichVu = new DichVuXuatHuy(
            khoPhieuXuatHuy.Object,
            khoLoThuoc.Object,
            khoThuoc.Object,
            donViCongViec.Object,
            nguCanhAdmin,
            trucSuKien.Object);

        // Act
        dichVu.DuyetPhieuXuatHuy(99, NgayCoDinh.AddMinutes(15));

        // Assert: duyệt thành công mà không động tới tồn kho hay ném NgoaiLeKhongDuTonKho
        Assert.True(phieuXuatHuy.TuPhieuDoiTraHangLoi);
        Assert.Equal(TrangThaiChungTu.HoanTat, phieuXuatHuy.TrangThai);
        Assert.Equal(1, phieuXuatHuy.IdNguoiDuyet);
        Assert.Equal(0, loHetTon.SoLuongTon);
        Assert.Equal(TrangThaiLoThuoc.HetTon, loHetTon.TrangThai);
        khoLoThuoc.Verify(kho => kho.CapNhat(It.IsAny<LoThuoc>(), It.IsAny<IDonViCongViec?>()), Times.Never);
        donViCongViec.Verify(donVi => donVi.XacNhanGiaoDich(), Times.Once);
    }

    [Fact]
    public void PhieuNhap_TongTienNhap_PhaiTinhLaiVatVaChietKhauKhiSuaDong()
    {
        // Arrange
        var phieuNhap = new PhieuNhap("PN-VAT-01", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2);
        ChiTietPhieuNhap dong1 = phieuNhap.ThemDongChiTiet(
            idThuoc: 1,
            soLo: "LOT-V1",
            ngaySanXuat: NgayCoDinh.AddMonths(-2),
            hanSuDung: NgayCoDinh.AddMonths(12),
            soLuong: 10,
            donGiaNhap: 10_000m,
            thoiDiemHienTai: NgayCoDinh);

        // Áp dụng chiết khấu = 20,000 và VAT = 10% trên 80,000 => VAT = 8,000, Tổng = 88,000
        phieuNhap.CapNhatDieuKhoanTaiChinh(soTienChietKhau: 20_000m, phanTramVat: 10m, soTienDaThanhToan: 30_000m, thoiDiemHienTai: NgayCoDinh);
        Assert.Equal(8_000m, phieuNhap.SoTienVat);
        Assert.Equal(88_000m, phieuNhap.TongTienNhap);

        // Act: thêm dòng thứ 2 (100,000) -> tạm tính 200,000, ròng 180,000, VAT 18,000, Tổng 198,000
        phieuNhap.ThemDongChiTiet(
            idThuoc: 2,
            soLo: "LOT-V2",
            ngaySanXuat: NgayCoDinh.AddMonths(-2),
            hanSuDung: NgayCoDinh.AddMonths(12),
            soLuong: 5,
            donGiaNhap: 20_000m,
            thoiDiemHienTai: NgayCoDinh);

        Assert.Equal(18_000m, phieuNhap.SoTienVat);
        Assert.Equal(198_000m, phieuNhap.TongTienNhap);

        // Act: xóa dòng thứ 1 (100,000) -> tạm tính 100,000, ròng 80,000, VAT 8,000, Tổng 88,000
        phieuNhap.XoaDongChiTiet(dong1.IdThuoc, dong1.SoLo, NgayCoDinh);
        Assert.Equal(8_000m, phieuNhap.SoTienVat);
        Assert.Equal(88_000m, phieuNhap.TongTienNhap);
    }

    [Fact]
    public void LayBaoCaoNhapHangVaCongNo_PhaiBaoGomSoTienDaTraTruocKhiNhap()
    {
        // Arrange
        var nhaCungCap = new NhaCungCap("NCC01", "DHG Pharma", congNoHienTai: 300_000m, id: 1);
        var cacDongNhap = new List<DongBaoCaoNhapHangNcc>
        {
            new(
                IdPhieuNhap: 1,
                MaPhieuNhap: "PN-01",
                NgayLap: NgayCoDinh,
                IdNhaCungCap: 1,
                MaNhaCungCap: "NCC01",
                TenNhaCungCap: "DHG Pharma",
                CongNoHienTai: 300_000m,
                TrangThai: TrangThaiChungTu.HoanTat,
                TongTienNhap: 1_000_000m,
                SoDongChiTiet: 2,
                SoTienDaThanhToan: 400_000m)
        };

        var khoLoThuoc = new Mock<IKhoLoThuoc>(MockBehavior.Strict);
        var khoPhieuNhap = new Mock<IKhoPhieuNhap>(MockBehavior.Strict);
        var khoNcc = new Mock<IKhoNhaCungCap>(MockBehavior.Strict);
        var khoThanhToanCongNo = new Mock<IKhoPhieuThanhToanCongNo>(MockBehavior.Strict);
        INguoiDungHienTai nguCanh = TaoNguCanhNguoiDung(2, "kho01", VaiTroNguoiDung.ThuKho);

        khoPhieuNhap.Setup(kho => kho.LayDongBaoCaoNhapHang(NgayCoDinh, NgayCoDinh, null, null)).Returns(cacDongNhap);
        khoNcc.Setup(kho => kho.LayTatCa(null, true, null)).Returns([nhaCungCap]);
        khoThanhToanCongNo.Setup(kho => kho.LayTongTienDaThanhToanHoanTatTheoNcc(NgayCoDinh, NgayCoDinh, null, null))
            .Returns(new Dictionary<int, decimal> { [1] = 300_000m });

        var dichVuBaoCao = new DichVuBaoCaoKho(
            khoLoThuoc.Object,
            khoPhieuNhap.Object,
            khoNcc.Object,
            nguCanh,
            khoThanhToanCongNo.Object);

        // Act
        KetQuaBaoCaoNhapHangCongNo ketQua = dichVuBaoCao.LayBaoCaoNhapHangVaCongNo(NgayCoDinh, NgayCoDinh);

        // Assert: 300,000 phiếu chi công nợ + 400,000 trả trước trên phiếu nhập = 700,000
        Assert.Equal(700_000m, ketQua.TongCongNoDaTraTrongKy);
        TomTatCongNoNcc tomTat = Assert.Single(ketQua.TomTatNhaCungCap);
        Assert.Equal(700_000m, tomTat.TongDaThanhToanTrongKy);
        Assert.Equal(1_000_000m, tomTat.TongTienNhapTrongKy);
        Assert.Equal(300_000m, tomTat.CongNoHienTai);
    }
}
