using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using Xunit;

namespace NhaThuoc.KiemThuDonVi.HeThong;

public sealed class KiemThuKiemTraVaiTro
{
    private sealed class NguCanhNguoiDungGia : INguoiDungHienTai
    {
        public int? IdNguoiDung { get; set; }
        public string? TenDangNhap { get; set; }
        public string? HoTen { get; set; }
        public VaiTroNguoiDung? VaiTro { get; set; }
        public bool DaDangNhap => IdNguoiDung is > 0 && VaiTro is not null;

        public void DatNguoiDungHienTai(int idNguoiDung, string tenDangNhap, string hoTen, VaiTroNguoiDung vaiTro)
        {
            IdNguoiDung = idNguoiDung;
            TenDangNhap = tenDangNhap;
            HoTen = hoTen;
            VaiTro = vaiTro;
        }

        public void XoaPhien()
        {
            IdNguoiDung = null;
            TenDangNhap = null;
            HoTen = null;
            VaiTro = null;
        }
    }

    [Fact]
    public void KiemTraVaiTro_PhamViChucNangDong_GhiDeVaKhoiPhucKhiDispose()
    {
        // Arrange
        var thuKho = new NguCanhNguoiDungGia { IdNguoiDung = 4, TenDangNhap = "kho01", HoTen = "Thủ kho", VaiTro = VaiTroNguoiDung.ThuKho };

        // Act & Assert — Ngoài phạm vi động: kiểm tra tĩnh từ chối ThuKho cho thao tác chỉ dành cho DuocSi
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            KiemTraVaiTro.YeuCauVaiTro(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi));

        // Act & Assert — Trong phạm vi động nơi ThuKho được cấp quyền: cho phép
        using (KiemTraVaiTro.BatDauPhamViChucNangDong([VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho]))
        {
            KiemTraVaiTro.YeuCauVaiTro(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
            Assert.True(KiemTraVaiTro.CoBatKyVaiTroNao(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi));
        }

        // Assert — Sau khi dispose: kiểm tra tĩnh được khôi phục
        Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
            KiemTraVaiTro.YeuCauVaiTro(thuKho, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi));
    }

    [Theory]
    [InlineData(VaiTroNguoiDung.ThuKho)]
    [InlineData(VaiTroNguoiDung.DuocSi)]
    public void KiemTraVaiTro_PhamViChucNangDong_KhongBaoGioNangQuyenChiDanhChoQuanTriVien(VaiTroNguoiDung vaiTroKhongPhaiAdmin)
    {
        // Arrange
        var nguoiDung = new NguCanhNguoiDungGia { IdNguoiDung = 4, TenDangNhap = "staff", HoTen = "Staff", VaiTro = vaiTroKhongPhaiAdmin };
        var quanTriVien = new NguCanhNguoiDungGia { IdNguoiDung = 1, TenDangNhap = "admin", HoTen = "Admin", VaiTro = VaiTroNguoiDung.QuanTriVien };

        // Act & Assert
        using (KiemTraVaiTro.BatDauPhamViChucNangDong([VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho, VaiTroNguoiDung.DuocSi]))
        {
            Assert.Throws<NgoaiLeKhongCoQuyenTruyCap>(() =>
                KiemTraVaiTro.YeuCauVaiTro(nguoiDung, VaiTroNguoiDung.QuanTriVien));
            Assert.False(KiemTraVaiTro.CoBatKyVaiTroNao(nguoiDung, VaiTroNguoiDung.QuanTriVien));

            // Quản trị viên vẫn được phép trong phạm vi động
            KiemTraVaiTro.YeuCauVaiTro(quanTriVien, VaiTroNguoiDung.QuanTriVien);
            Assert.True(KiemTraVaiTro.CoBatKyVaiTroNao(quanTriVien, VaiTroNguoiDung.QuanTriVien));
        }
    }
}
