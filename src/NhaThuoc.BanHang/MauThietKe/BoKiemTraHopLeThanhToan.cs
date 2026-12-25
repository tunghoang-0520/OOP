using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.MauThietKe;

internal static class BoKiemTraHopLeThanhToan
{
    public static int PhanQuyenVaKiemTraYeuCauBanHang(
        INguoiDungHienTai nguoiDungHienTai,
        ICungCapCauHinhHeThong? cungCapCauHinh,
        YeuCauHoanTatBanHang yeuCau,
        out DateTime ngayBan)
    {
        KiemTraVaiTro.YeuCauVaiTro(nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.DuocSi);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(nguoiDungHienTai);
        ArgumentNullException.ThrowIfNull(yeuCau);

        if (string.IsNullOrWhiteSpace(yeuCau.MaHoaDon))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn không được để trống.");
        }

        if (yeuCau.DanhSachMatHang is null || yeuCau.DanhSachMatHang.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Hóa đơn bán thuốc phải có ít nhất một dòng thuốc.");
        }

        ngayBan = yeuCau.NgayBan ?? DateTime.Now;

        if (yeuCau.BoQuaKhoaCanHan)
        {
            if (nguoiDungHienTai.VaiTro != VaiTroNguoiDung.QuanTriVien)
            {
                throw new NgoaiLeKhongCoQuyenTruyCap(
                    [VaiTroNguoiDung.QuanTriVien],
                    nguoiDungHienTai.VaiTro,
                    "Chỉ Admin mới có quyền mở khóa xuất bán lô thuốc đang bị khóa cận hạn.");
            }

            if (cungCapCauHinh is not null && !cungCapCauHinh.HienTai.ChoPhepQuanTriMoKhoaCanHan)
            {
                throw new NgoaiLeQuyTacNghiepVu("Cấu hình hệ thống hiện không cho phép mở khóa xuất bán lô cận hạn.");
            }
        }

        return idNguoiThucHien;
    }

    public static Dictionary<int, List<YeuCauDongBanHang>> NhomVaKiemTraMatHang(
        IReadOnlyList<YeuCauDongBanHang> danhSachMatHang,
        out List<int> danhSachIdThuoc)
    {
        var nhomMatHang = new Dictionary<int, List<YeuCauDongBanHang>>();
        danhSachIdThuoc = new List<int>();

        foreach (YeuCauDongBanHang matHang in danhSachMatHang)
        {
            if (matHang is null) throw new NgoaiLeDuLieuKhongHopLe("Danh sách mặt hàng bán không được chứa phần tử null.");
            if (matHang.IdThuoc <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc cần bán phải lớn hơn 0.");
            if (matHang.SoLuong <= 0) throw new NgoaiLeDuLieuKhongHopLe("Số lượng bán của từng thuốc phải lớn hơn 0.");
            if (matHang.HeSoQuyDoi < 1) throw new NgoaiLeDuLieuKhongHopLe("Tỷ lệ quy đổi đơn vị phải lớn hơn hoặc bằng 1.");
            if (matHang.DonGiaGhiDe.HasValue && matHang.DonGiaGhiDe.Value <= 0)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Đơn giá bán phải lớn hơn 0.");
            }

            if (!nhomMatHang.TryGetValue(matHang.IdThuoc, out List<YeuCauDongBanHang>? danhSach))
            {
                danhSach = [];
                nhomMatHang[matHang.IdThuoc] = danhSach;
                danhSachIdThuoc.Add(matHang.IdThuoc);
            }

            danhSach.Add(matHang);
        }

        return nhomMatHang;
    }

    public static Dictionary<int, ThongTinTomTatThuocDto> NapThuocDangHoatDong(
        IDichVuTruyVanKho dichVuTruyVanKho,
        IReadOnlyList<int> danhSachIdThuoc)
    {
        // ISP: chỉ đọc thông tin thuốc từ subsystem kho qua IDichVuTruyVanKho
        var banDoThuoc = new Dictionary<int, ThongTinTomTatThuocDto>();
        foreach (int idThuoc in danhSachIdThuoc)
        {
            ThongTinTomTatThuocDto thuoc = dichVuTruyVanKho.LayThongTinThuoc(idThuoc)
                ?? throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy thông tin thuốc #{idThuoc} trong danh mục kho.");

            if (!thuoc.DangHoatDong)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Thuốc '{thuoc.TenThuoc}' đã ngừng kinh doanh, không thể xuất bán.");
            }

            banDoThuoc[idThuoc] = thuoc;
        }

        return banDoThuoc;
    }

    public static int KiemTraYeuCauHuy(INguoiDungHienTai nguoiDungHienTai, int idHoaDon, string lyDo)
    {
        KiemTraVaiTro.YeuCauVaiTro(nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien);
        int idNguoiThucHien = KiemTraVaiTro.YeuCauIdNguoiDungHienTai(nguoiDungHienTai);

        if (idHoaDon <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã hóa đơn cần hủy phải lớn hơn 0.");
        if (string.IsNullOrWhiteSpace(lyDo)) throw new NgoaiLeDuLieuKhongHopLe("Lý do hủy hóa đơn không được để trống.");

        return idNguoiThucHien;
    }
}
