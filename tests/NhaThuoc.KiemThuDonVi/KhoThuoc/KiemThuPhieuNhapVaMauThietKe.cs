using Moq;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.MauThietKe;
using NhaThuoc.KhoThuoc.KhoDuLieu;
using NhaThuoc.KhoThuoc.DichVu;

namespace NhaThuoc.KiemThuDonVi.KhoThuoc;

public sealed class KiemThuPhieuNhapVaMauThietKe
{
    private static readonly DateTime NgayCoDinh = new(2026, 12, 1);

    private sealed class BoXuatBaoCaoGia(string maDinhDang, string tenHienThi, string phanMoRongTep) : IBoXuatBaoCao
    {
        public string MaDinhDang { get; } = maDinhDang;
        public string TenHienThi { get; } = tenHienThi;
        public string PhanMoRongTep { get; } = phanMoRongTep;

        public void XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat)
        {
        }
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

    private sealed class ChungTuDoiTraGia : ChungTuCoSo
    {
        private readonly decimal _soTienHoan;
        private readonly int _soDong;

        public ChungTuDoiTraGia(
            string maPhieuDoiTra,
            DateTime ngayLap,
            int idNguoiLap,
            decimal soTienHoan,
            int soDong,
            TrangThaiChungTu trangThai = TrangThaiChungTu.HoanTat)
            : base(maPhieuDoiTra, ngayLap, idNguoiLap, trangThai)
        {
            _soTienHoan = soTienHoan;
            _soDong = soDong;
        }

        public override string MaLoaiChungTu => "RETURN";

        public override decimal TinhTongTien() => _soTienHoan;

        public override void KiemTraBatBienNghiepVu()
        {
            if (_soTienHoan <= 0m || _soDong <= 0)
            {
                throw new NgoaiLeQuyTacNghiepVu("Chứng từ Stub đổi trả không hợp lệ.");
            }
        }

        public override TomTatSoCaiChungTu LayTomTatSoCai() =>
            new(MaLoaiChungTu, MaChungTu, NgayLap, TrangThai, _soTienHoan, _soDong, "Stub Return TV2");
    }

    [Theory]
    [InlineData("2026-06-01", "2026-06-01")]
    [InlineData("2026-06-01", "2026-05-30")]
    public void UT06_ThemDongChiTiet_KhiHanSuDungTruocHoacBangNgaySanXuat_PhaiNemNgoaiLeDuLieu(
        string chuoiNgaySanXuat,
        string chuoiHanSuDung)
    {
        // Arrange
        var phieuNhap = new PhieuNhap("PN-UT06-01", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2);
        DateTime ngaySanXuat = DateTime.ParseExact(chuoiNgaySanXuat, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        DateTime hanSuDung = DateTime.ParseExact(chuoiHanSuDung, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        // Act & Assert
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            phieuNhap.ThemDongChiTiet(
                idThuoc: 1,
                soLo: "LOT-BAD-DATE",
                ngaySanXuat: ngaySanXuat,
                hanSuDung: hanSuDung,
                soLuong: 10,
                donGiaNhap: 45_000m,
                thoiDiemHienTai: NgayCoDinh));
    }

    [Fact]
    public void UT06_ThemDongChiTiet_KhiHanDungConLaiDuoiHoacBang30Ngay_PhaiNemNgoaiLeQuyTac()
    {
        // Arrange
        var phieuNhap = new PhieuNhap("PN-UT06-02", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2);
        DateTime ngaySanXuat = NgayCoDinh.AddMonths(-2);

        // Act & Assert (Boundary: HSD == NgayNhap + 30 => vi phạm BR01)
        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            phieuNhap.ThemDongChiTiet(
                idThuoc: 1,
                soLo: "LOT-30D",
                ngaySanXuat: ngaySanXuat,
                hanSuDung: NgayCoDinh.AddDays(30),
                soLuong: 10,
                donGiaNhap: 45_000m,
                thoiDiemHienTai: NgayCoDinh));
        Assert.Contains("BR01", ngoaiLe.Message);

        // Boundary +1: HSD == NgayNhap + 31 => hợp lệ
        ChiTietPhieuNhap dongDaThem = phieuNhap.ThemDongChiTiet(
            idThuoc: 1,
            soLo: "LOT-31D",
            ngaySanXuat: ngaySanXuat,
            hanSuDung: NgayCoDinh.AddDays(31),
            soLuong: 10,
            donGiaNhap: 45_000m,
            thoiDiemHienTai: NgayCoDinh);
        Assert.Single(phieuNhap.DanhSachChiTiet);
        Assert.Equal(450_000m, phieuNhap.TinhTongTien());
        Assert.Equal(450_000m, dongDaThem.ThanhTien);
    }

    [Fact]
    public void UT07_DuyetPhieu_KhiGoiHaiLan_PhaiNemNgoaiLeChuyenTrangThai()
    {
        // Arrange
        var phieuNhap = new PhieuNhap("PN-UT07-01", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2, id: 10);
        phieuNhap.ThemDongChiTiet(1, "LOT-10", NgayCoDinh.AddMonths(-3), NgayCoDinh.AddYears(1), 20, 40_000m, NgayCoDinh);
        IReadOnlyList<LoThuoc> danhSachLo = phieuNhap.DuyetPhieu(NgayCoDinh);
        Assert.Single(danhSachLo);
        Assert.Equal(TrangThaiChungTu.HoanTat, phieuNhap.TrangThai);

        // Act & Assert
        Assert.Throws<NgoaiLeChuyenTrangThaiKhongHopLe>(() => phieuNhap.DuyetPhieu(NgayCoDinh.AddMinutes(5)));
    }

    [Fact]
    public void UT07_HuyPhieu_KhiDaHoanTatVaCoLoDaSuDung_PhaiNemNgoaiLeQuyTac()
    {
        // Arrange
        var phieuNhap = new PhieuNhap("PN-UT07-02", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2, id: 11);
        phieuNhap.ThemDongChiTiet(1, "LOT-11", NgayCoDinh.AddMonths(-3), NgayCoDinh.AddYears(1), 20, 40_000m, NgayCoDinh);
        phieuNhap.DuyetPhieu(NgayCoDinh);

        // Act
        NgoaiLeQuyTacNghiepVu ngoaiLe = Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            phieuNhap.HuyPhieu(coLoDaSuDung: true, lyDo: "Thử hủy sau khi đã bán", thoiDiemHienTai: NgayCoDinh.AddHours(1)));

        // Assert
        Assert.Contains("BR02", ngoaiLe.Message);
        Assert.Equal(TrangThaiChungTu.HoanTat, phieuNhap.TrangThai);
    }

    [Fact]
    public void UT08_TaoBoXuat_KhiDangKyVaMoRongDong_PhaiTraVeBoXuatKhop()
    {
        // Arrange (GoF Factory Method + Live OCP không sửa code Factory cũ)
        var nhaMay = new NhaMayXuatBaoCaoFactory([
            new BoXuatBaoCaoGia("EXCEL", "Excel (.xlsx)", ".xlsx"),
            new BoXuatBaoCaoGia("PDF", "PDF (.pdf)", ".pdf")
        ]);

        // Act
        nhaMay.DangKy(new BoXuatBaoCaoGia("CSV", "CSV UTF-8 (.csv)", ".csv"));
        IBoXuatBaoCao xuatExcel = nhaMay.TaoBoXuat("excel");
        IBoXuatBaoCao xuatPdf = nhaMay.TaoBoXuat("PDF");
        IBoXuatBaoCao xuatCsv = nhaMay.TaoBoXuat("CSV");
        IReadOnlyList<TuyChonDinhDangBaoCao> cacDinhDang = nhaMay.LayCacDinhDangHoTro();

        // Assert
        Assert.Equal("EXCEL", xuatExcel.MaDinhDang);
        Assert.Equal("PDF", xuatPdf.MaDinhDang);
        Assert.Equal("CSV", xuatCsv.MaDinhDang);
        Assert.Equal(3, cacDinhDang.Count);
        Assert.Contains(cacDinhDang, dinhDang => dinhDang.MaDinhDang == "CSV" && dinhDang.PhanMoRongTep == ".csv");
    }

    [Fact]
    public void UT08_TaoBoXuat_KhiDinhDangKhongHoTro_PhaiNemNgoaiLeQuyTac()
    {
        // Arrange
        var nhaMay = new NhaMayXuatBaoCaoFactory([new BoXuatBaoCaoGia("EXCEL", "Excel (.xlsx)", ".xlsx")]);

        // Act & Assert
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() => nhaMay.TaoBoXuat("XML"));
    }

    [Fact]
    public void UT09_PhanBoVaTruKhoFefo_VoiRepoVaTrucSuKienGia_PhaiTruKhoVaPhatSuKienTonKho()
    {
        // Arrange ([Mock chéo TV2 #1]: IKhoThuoc, IKhoLoThuoc, IDonViCongViec, ITrucSuKienNhaThuoc)
        var thuoc = new Thuoc("TH001", "Paracetamol 500mg", "Paracetamol", "Hộp", 65_000m, dinhMucTonToiThieu: 20, id: 1);
        var loThuoc = new LoThuoc(
            idThuoc: 1,
            idPhieuNhap: 1,
            soLo: "LOT-UT09",
            ngaySanXuat: NgayCoDinh.AddMonths(-4),
            hanSuDung: NgayCoDinh.AddDays(25),
            soLuongNhapBanDau: 50,
            soLuongTon: 25,
            giaVonLichSu: 45_000m,
            id: 100);

        var khoThuocGia = new Mock<IKhoThuoc>(MockBehavior.Strict);
        var khoLoThuocGia = new Mock<IKhoLoThuoc>(MockBehavior.Strict);
        var donViCongViecGia = new Mock<IDonViCongViec>(MockBehavior.Strict);
        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>(MockBehavior.Strict);

        donViCongViecGia.SetupGet(donVi => donVi.DangCoGiaoDich).Returns(true);
        khoThuocGia.Setup(kho => kho.LayTheoId(1, donViCongViecGia.Object)).Returns(thuoc);
        khoLoThuocGia.Setup(kho => kho.LayCacLoDuocPhepBanTheoThuoc(1, NgayCoDinh, donViCongViecGia.Object)).Returns([loThuoc]);
        khoLoThuocGia.Setup(kho => kho.CapNhat(loThuoc, donViCongViecGia.Object));
        trucSuKienGia.Setup(truc => truc.PhatSuKien(It.IsAny<SuKienTonKhoThayDoi>()));

        var dichVu = new DichVuKho(khoThuocGia.Object, khoLoThuocGia.Object, new BoPhanBoFefo(), trucSuKienGia.Object);

        // Act
        IReadOnlyList<KetQuaPhanBoLo> ketQuaPhanBo = dichVu.PhanBoVaTruKhoFefo(1, 10, NgayCoDinh, donViCongViecGia.Object);

        // Assert
        KetQuaPhanBoLo loDuocPhanBo = Assert.Single(ketQuaPhanBo);
        Assert.Equal(100, loDuocPhanBo.IdLoThuoc);
        Assert.Equal(10, loDuocPhanBo.SoLuongPhanBo);
        Assert.Equal(15, loThuoc.SoLuongTon);

        khoLoThuocGia.Verify(kho => kho.CapNhat(loThuoc, donViCongViecGia.Object), Times.Once);
        trucSuKienGia.Verify(truc => truc.PhatSuKien(It.Is<SuKienTonKhoThayDoi>(suKien =>
            suKien.IdThuoc == 1
            && suKien.SoLuongTonHienTai == 15
            && suKien.DinhMucTonToiThieu == 20
            && suKien.HanSuDungGanNhat == NgayCoDinh.AddDays(25))), Times.Once);
    }

    [Fact]
    public void UT10_TaoTomTatKiemToan_VoiPhieuNhapVaHoaDonGia_PhaiTongHopDaHinh()
    {
        // Arrange ([Stub chéo TV2 #2]: chứng minh Cross-Module LSP trên ChungTuCoSo với 0 cast)
        var phieuNhap = new PhieuNhap("PN-UT10", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2, id: 1);
        phieuNhap.ThemDongChiTiet(1, "LOT-10", NgayCoDinh.AddMonths(-2), NgayCoDinh.AddYears(1), 10, 50_000m, NgayCoDinh);
        phieuNhap.DuyetPhieu(NgayCoDinh); // 500,000 VNĐ (HoanTat)

        var hoaDonGia1 = new ChungTuHoaDonGia(
            maHoaDon: "HD-STUB-01",
            ngayLap: NgayCoDinh,
            idNguoiLap: 3,
            tongTien: 325_000m,
            soDong: 2,
            trangThai: TrangThaiChungTu.HoanTat);

        var hoaDonGia2 = new ChungTuHoaDonGia(
            maHoaDon: "HD-STUB-02",
            ngayLap: NgayCoDinh,
            idNguoiLap: 3,
            tongTien: 130_000m,
            soDong: 1,
            trangThai: TrangThaiChungTu.HoanTat);

        var phieuNhapTam = new PhieuNhap("PN-UT10-DRAFT", NgayCoDinh, idNhaCungCap: 1, idNguoiLap: 2, id: 3);
        phieuNhapTam.ThemDongChiTiet(2, "LOT-11", NgayCoDinh.AddMonths(-2), NgayCoDinh.AddYears(1), 5, 30_000m, NgayCoDinh); // Nhap

        var boKiemToan = new BoKiemToanChungTu();

        // Act
        BaoCaoKiemToanChungTu baoCao = boKiemToan.TaoTomTatKiemToan([phieuNhap, hoaDonGia1, hoaDonGia2, phieuNhapTam]);

        // Assert
        Assert.Equal(4, baoCao.TongSoChungTu);
        Assert.Equal(3, baoCao.SoHoanTat);
        Assert.Equal(1, baoCao.SoNhap);
        Assert.Equal(0, baoCao.SoDaHuy);
        Assert.Equal(955_000m, baoCao.TongTienHoanTat);

        PhanBoTheoLoaiChungTu phanBoNhap = Assert.Single(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "PN");
        Assert.Equal(2, phanBoNhap.SoLuong);
        Assert.Equal(650_000m, phanBoNhap.TongTien);

        PhanBoTheoLoaiChungTu phanBoHoaDon = Assert.Single(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "HD");
        Assert.Equal(2, phanBoHoaDon.SoLuong);
        Assert.Equal(455_000m, phanBoHoaDon.TongTien);
    }

    [Fact]
    public void BoKiemToanChungTu_VoiPhieuNhapVaPhieuDoiTraGia_TongHopDaHinh()
    {
        // Arrange (Cross-Module LSP: PhieuNhap + ChungTuDoiTraGia qua ChungTuCoSo, 0 cast)
        var ngayNhap = new DateTime(2026, 11, 1, 8, 0, 0);
        var phieuNhap = new PhieuNhap("PN-LSP", ngayNhap, idNhaCungCap: 1, idNguoiLap: 2, ngayTao: ngayNhap);
        phieuNhap.ThemDongChiTiet(
            idThuoc: 1,
            soLo: "LOT-LSP",
            ngaySanXuat: new DateTime(2026, 1, 1),
            hanSuDung: new DateTime(2028, 1, 1),
            soLuong: 10,
            donGiaNhap: 40_000m,
            thoiDiemHienTai: ngayNhap);
        phieuNhap.DuyetPhieu(ngayNhap);

        var phieuDoiTraGia = new ChungTuDoiTraGia(
            maPhieuDoiTra: "PDT-DAY7-OK",
            ngayLap: new DateTime(2026, 11, 27, 16, 0, 0),
            idNguoiLap: 3,
            soTienHoan: 130_000m,
            soDong: 1,
            trangThai: TrangThaiChungTu.HoanTat);

        var boKiemToan = new BoKiemToanChungTu();

        // Act
        BaoCaoKiemToanChungTu baoCao = boKiemToan.TaoTomTatKiemToan([phieuNhap, phieuDoiTraGia]);

        // Assert
        Assert.Equal(2, baoCao.TongSoChungTu);
        Assert.Equal(2, baoCao.SoHoanTat);
        Assert.Equal(530_000m, baoCao.TongTienHoanTat); // 400,000 + 130,000
        Assert.Contains(baoCao.PhanBoTheoLoai, phanBo => phanBo.MaLoaiChungTu == "RETURN" && phanBo.TongTien == 130_000m);
    }

    [Fact]
    public void PhanBoVaTruKhoFefo_VoiBoDangKySauCommit_HoanPhatSuKienDenKhiCommitVaBoKhiRollback()
    {
        // Arrange
        var ngayBan = new DateTime(2026, 6, 1);
        var thuoc = new Thuoc(
            maThuoc: "DRG-010",
            tenThuoc: "Paracetamol 500mg",
            hoatChat: "Paracetamol",
            donViTinh: "Tablet",
            giaNiemYet: 1500m,
            dinhMucTonToiThieu: 10,
            dangHoatDong: true,
            id: 10);

        var loThuoc = new LoThuoc(
            idThuoc: 10,
            idPhieuNhap: 1,
            soLo: "LOT-001",
            ngaySanXuat: new DateTime(2025, 1, 1),
            hanSuDung: new DateTime(2027, 1, 1),
            soLuongNhapBanDau: 50,
            soLuongTon: 50,
            giaVonLichSu: 1000m,
            id: 100);

        var danhSachSuKien = new List<SuKienTonKhoThayDoi>();
        var khoThuocGia = new Mock<IKhoThuoc>();
        khoThuocGia
            .Setup(kho => kho.LayTheoId(10, It.IsAny<IDonViCongViec?>()))
            .Returns(thuoc);

        var khoLoThuocGia = new Mock<IKhoLoThuoc>();
        khoLoThuocGia
            .Setup(kho => kho.LayCacLoDuocPhepBanTheoThuoc(10, ngayBan, It.IsAny<IDonViCongViec?>()))
            .Returns(new[] { loThuoc });

        var trucSuKienGia = new Mock<ITrucSuKienNhaThuoc>();
        trucSuKienGia
            .Setup(truc => truc.PhatSuKien(It.IsAny<SuKienTonKhoThayDoi>()))
            .Callback<SuKienTonKhoThayDoi>(danhSachSuKien.Add);

        var dichVu = new DichVuKho(
            khoThuocGia.Object,
            khoLoThuocGia.Object,
            new BoPhanBoFefo(),
            trucSuKienGia.Object);

        var donViCongViec = new DonViCongViecGiaSauCommit();

        // Act & Assert 1: Defer publication until XacNhanGiaoDich()
        donViCongViec.BatDauGiaoDich();
        dichVu.PhanBoVaTruKhoFefo(10, 10, ngayBan, donViCongViec);
        Assert.Empty(danhSachSuKien);

        donViCongViec.XacNhanGiaoDich();
        var suKienDaPhat = Assert.Single(danhSachSuKien);
        Assert.Equal(10, suKienDaPhat.IdThuoc);
        Assert.Equal(40, suKienDaPhat.SoLuongTonHienTai);

        // Act & Assert 2: Drop queued event on HoanTacGiaoDich()
        danhSachSuKien.Clear();
        donViCongViec.BatDauGiaoDich();
        dichVu.PhanBoVaTruKhoFefo(10, 5, ngayBan, donViCongViec);
        Assert.Empty(danhSachSuKien);

        donViCongViec.HoanTacGiaoDich();
        Assert.Empty(danhSachSuKien);
    }

    private sealed class DonViCongViecGiaSauCommit : IDonViCongViec, IDangKySauCommit
    {
        private readonly List<Action> _cacHanhDongSauCommit = [];

        public bool DangCoGiaoDich { get; private set; }

        public void BatDauGiaoDich()
        {
            DangCoGiaoDich = true;
            _cacHanhDongSauCommit.Clear();
        }

        public void DangKySauCommit(Action hanhDong)
        {
            ArgumentNullException.ThrowIfNull(hanhDong);

            if (DangCoGiaoDich)
            {
                _cacHanhDongSauCommit.Add(hanhDong);
            }
            else
            {
                hanhDong();
            }
        }

        public void XacNhanGiaoDich()
        {
            DangCoGiaoDich = false;
            var cacHanhDong = _cacHanhDongSauCommit.ToArray();
            _cacHanhDongSauCommit.Clear();

            foreach (Action hanhDong in cacHanhDong)
            {
                hanhDong();
            }
        }

        public void HoanTacGiaoDich()
        {
            DangCoGiaoDich = false;
            _cacHanhDongSauCommit.Clear();
        }

        public void Dispose()
        {
            DangCoGiaoDich = false;
            _cacHanhDongSauCommit.Clear();
        }
    }
}
