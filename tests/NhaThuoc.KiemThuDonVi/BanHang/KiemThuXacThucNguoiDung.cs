using Moq;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.BanHang.DichVu;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.KiemThuDonVi.BanHang;

/// <summary>
/// Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Đổi mật khẩu cá nhân &amp; Đăng xuất qua DichVuXacThucNguoiDung (BFD 1.1, 1.3).
/// </summary>
public sealed class KiemThuXacThucNguoiDung
{
    private sealed class BoBamMatKhauGia : IBoBamMatKhau
    {
        public string BamMatKhau(string matKhauThuan) => $"TEST_HASH::{matKhauThuan}";

        public bool XacThucMatKhau(string matKhauThuan, string chuoiBamLuuTru) =>
            string.Equals(chuoiBamLuuTru, $"TEST_HASH::{matKhauThuan}", StringComparison.Ordinal);
    }

    [Fact]
    public void UT35_DichVuXacThucNguoiDung_DoiMatKhauCaNhanVaDangXuat_KiemTraMatKhauVaXoaPhien()
    {
        // Arrange
        var boBam = new BoBamMatKhauGia();
        var duocSi = NguoiDung.TaoVoiMatKhauThuan(
            maNguoiDung: "NV003",
            tenDangNhap: "banhang01",
            matKhauThuan: "OldPassword@123",
            hoTen: "Lê Dược Sĩ",
            vaiTro: VaiTroNguoiDung.DuocSi,
            boBamMatKhau: boBam);
        duocSi.GanId(3);

        var khoNguoiDungGia = new Mock<IKhoNguoiDung>(MockBehavior.Strict);
        khoNguoiDungGia.Setup(kho => kho.LayTheoId(3, null)).Returns(duocSi);
        khoNguoiDungGia.Setup(kho => kho.CapNhat(duocSi, null));

        var nguCanh = new NguCanhNguoiDungHienTai();
        var dichVu = new DichVuXacThucNguoiDung(khoNguoiDungGia.Object, boBam, nguCanh);

        // Act & Assert 1 — Chưa đăng nhập bị chặn bằng NgoaiLeKhongCoQuyenTruyCap
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVu.DoiMatKhauCaNhan("OldPassword@123", "NewPassword@456"));

        // Đăng nhập bối cảnh DuocSi (mọi vai trò đều được đổi mật khẩu cá nhân)
        nguCanh.DatNguoiDungHienTai(3, "banhang01", "Lê Dược Sĩ", VaiTroNguoiDung.DuocSi);

        // Act & Assert 2 — Nhập sai mật khẩu hiện tại bị chặn, không gọi CapNhat
        Assert.Throws<NgoaiLeQuyTacNghiepVu>(() =>
            dichVu.DoiMatKhauCaNhan("WrongCurrent@999", "NewPassword@456"));
        khoNguoiDungGia.Verify(kho => kho.CapNhat(It.IsAny<NguoiDung>(), null), Times.Never);

        // Act & Assert 3 — Mật khẩu mới < 6 ký tự bị chặn bằng NgoaiLeDuLieuKhongHopLe
        Assert.Throws<NgoaiLeDuLieuKhongHopLe>(() =>
            dichVu.DoiMatKhauCaNhan("OldPassword@123", "12345"));

        // Act & Assert 4 — Đổi mật khẩu cá nhân thành công
        dichVu.DoiMatKhauCaNhan("OldPassword@123", "NewPassword@456");

        Assert.True(duocSi.XacThucMatKhau("NewPassword@456", boBam));
        Assert.False(duocSi.XacThucMatKhau("OldPassword@123", boBam));
        khoNguoiDungGia.Verify(kho => kho.CapNhat(duocSi, null), Times.Once);

        // Act & Assert 5 — DangXuat xóa sạch phiên đăng nhập trong INguoiDungHienTai
        dichVu.DangXuat();
        Assert.False(nguCanh.DaDangNhap);
        Assert.Null(nguCanh.IdNguoiDung);
        Assert.Null(nguCanh.VaiTro);
    }

    [Theory]
    [InlineData(VaiTroNguoiDung.DuocSi)]
    [InlineData(VaiTroNguoiDung.ThuKho)]
    public void QuanLyNguoiDung_BoiKhongPhaiQuanTriVien_NemNgoaiLeKhongCoQuyen(VaiTroNguoiDung vaiTro)
    {
        // Arrange
        var boBam = new BoBamMatKhauGia();
        var khoNguoiDungGia = new Mock<IKhoNguoiDung>(MockBehavior.Strict);
        var nguCanh = new NguCanhNguoiDungHienTai();
        nguCanh.DatNguoiDungHienTai(5, "staff", "Nhân Viên", vaiTro);

        var dichVu = new DichVuXacThucNguoiDung(khoNguoiDungGia.Object, boBam, nguCanh);

        // Act & Assert
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVu.TimKiemNguoiDung());
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVu.TaoNguoiDung("NV099", "newuser", "Pass@123", "User Mới", VaiTroNguoiDung.DuocSi));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVu.CapNhatNguoiDung(10, "Tên Mới"));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            dichVu.DatLaiMatKhauNguoiDung(10, "NewPass@123"));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVu.KhoaNguoiDung(10));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVu.MoKhoaNguoiDung(10));
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() => dichVu.XoaNguoiDung(10));
    }
}
