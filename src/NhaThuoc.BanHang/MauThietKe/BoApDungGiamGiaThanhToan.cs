using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;

namespace NhaThuoc.BanHang.MauThietKe;

// Strategy & nghiệp vụ giảm giá (CTKM / Hạng thẻ / Đổi điểm / Giảm giá tay)
internal static class BoApDungGiamGiaThanhToan
{
    public static (IChienLuocGiamGiaStrategy ChienLuoc, KhuyenMai? KhuyenMaiApDung) ChonVaKiemTraKhuyenMai(
        BoChonChienLuocGiamGia boChon,
        string? maChienLuocGiamGia,
        DateTime ngayBan)
    {
        IChienLuocGiamGiaStrategy chienLuocGiamGia = boChon.ChonChienLuoc(maChienLuocGiamGia);
        KhuyenMai? khuyenMaiApDung = chienLuocGiamGia.KhuyenMaiLienKet;

        if (khuyenMaiApDung is not null)
        {
            if (!khuyenMaiApDung.ConLuotSuDung())
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' đã hết lượt sử dụng (BR14).");
            }

            if (!khuyenMaiApDung.CoHieuLucNgay(ngayBan))
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' đang bị khóa hoặc đã hết hiệu lực tại ngày {ngayBan:dd/MM/yyyy} (BR14).");
            }
        }

        return (chienLuocGiamGia, khuyenMaiApDung);
    }

    public static void KiemTraDieuKienKhuyenMaiTrongGiaoDich(
        KhuyenMai? khuyenMaiApDung,
        KhachHang? khachHang,
        Dictionary<int, ThongTinTomTatThuocDto> banDoThuoc,
        DateTime ngayBan)
    {
        if (khuyenMaiApDung is null) return;

        if (!khuyenMaiApDung.ConLuotSuDung())
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' đã hết lượt sử dụng (BR14).");
        }

        if (!khuyenMaiApDung.CoHieuLucNgay(ngayBan))
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' đang bị khóa hoặc đã hết hiệu lực tại ngày {ngayBan:dd/MM/yyyy} (BR14).");
        }

        if (!khuyenMaiApDung.DuDieuKienChoKhachHang(khachHang))
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Khách hàng không đạt hạng thành viên tối thiểu ({khuyenMaiApDung.HangKhachHangToiThieu}) để áp dụng khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' (BR14).");
        }

        if (khuyenMaiApDung.PhamViApDung == PhamViApDungKhuyenMai.ToanHoaDon) return;

        bool coThuocKhop = banDoThuoc.Values.Any(thuoc => KhopPhamVi(khuyenMaiApDung, thuoc));
        bool coThuocKhongKeDonHopLe = banDoThuoc.Values.Any(thuoc => !thuoc.LaThuocKeDon && KhopPhamVi(khuyenMaiApDung, thuoc));

        if (!coThuocKhongKeDonHopLe)
        {
            string loiPhamVi = coThuocKhop
                ? $"Chương trình khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}' không áp dụng cho thuốc kê đơn (Rx)."
                : $"Giỏ hàng không có thuốc không kê đơn phù hợp phạm vi áp dụng của khuyến mãi '{khuyenMaiApDung.MaKhuyenMai}'.";
            throw new NgoaiLeQuyTacNghiepVu(loiPhamVi);
        }
    }

    public static void ApDungGiamGiaHoaDon(
        YeuCauHoanTatBanHang yeuCau,
        HoaDon hoaDon,
        KhachHang? khachHang,
        IChienLuocGiamGiaStrategy chienLuocGiamGia,
        Dictionary<int, ThongTinTomTatThuocDto> banDoThuoc,
        INguoiDungHienTai nguoiDungHienTai,
        ICungCapCauHinhHeThong? cungCapCauHinh,
        DateTime ngayBan)
    {
        bool coChienLuocGiamGia = !string.IsNullOrWhiteSpace(yeuCau.MaChienLuocGiamGia)
            && !string.Equals(yeuCau.MaChienLuocGiamGia.Trim(), HoaDon.MaChienLuocGiamGiaMacDinh, StringComparison.OrdinalIgnoreCase);

        if (yeuCau.SoDiemQuyDoi < 0) throw new NgoaiLeDuLieuKhongHopLe("Số điểm tích lũy quy đổi không được âm.");
        if (yeuCau.SoTienGiamThuCong < 0m) throw new NgoaiLeDuLieuKhongHopLe("Số tiền giảm giá tay không được âm.");

        bool coDonGiaGhiDe = yeuCau.DanhSachMatHang.Any(dong => dong is not null && dong.DonGiaGhiDe.HasValue);

        int soCheDoGiamGia = (coChienLuocGiamGia ? 1 : 0)
            + (yeuCau.SoDiemQuyDoi > 0 ? 1 : 0)
            + (yeuCau.SoTienGiamThuCong > 0m ? 1 : 0)
            + (coDonGiaGhiDe ? 1 : 0);

        if (soCheDoGiamGia > 1)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                "Chỉ được áp dụng 1 hình thức giảm giá trên mỗi hóa đơn (CTKM/Hạng thẻ, Đổi điểm tích lũy, Giảm giá tay, hoặc ghi đè đơn giá).");
        }

        if (yeuCau.SoDiemQuyDoi > 0)
        {
            ApDungGiamGiaQuyDoiDiem(yeuCau.SoDiemQuyDoi, hoaDon, khachHang, cungCapCauHinh, ngayBan);
        }
        else if (yeuCau.SoTienGiamThuCong > 0m)
        {
            ApDungGiamGiaThuCong(yeuCau.SoTienGiamThuCong, hoaDon, nguoiDungHienTai, cungCapCauHinh, ngayBan);
        }
        else
        {
            decimal tienGiam = chienLuocGiamGia.TinhGiamGiaChoThuoc(hoaDon, khachHang, banDoThuoc);
            string maApDung = chienLuocGiamGia.KhuyenMaiLienKet is not null && tienGiam <= 0m
                ? HoaDon.MaChienLuocGiamGiaMacDinh
                : chienLuocGiamGia.Ma;
            hoaDon.ApDungSoTienGiam(tienGiam, maApDung, ngayBan);
        }
    }

    public static bool ThuTachMaKhuyenMai(string? maChienLuoc, out string maKhuyenMai)
    {
        maKhuyenMai = string.Empty;
        if (string.IsNullOrWhiteSpace(maChienLuoc)) return false;

        string daCat = maChienLuoc.Trim();
        if (daCat.StartsWith(GiamGiaKhuyenMaiStrategy.TienToMa, StringComparison.OrdinalIgnoreCase))
        {
            maKhuyenMai = GiamGiaKhuyenMaiStrategy.TachMaKhuyenMai(daCat);
            return !string.IsNullOrWhiteSpace(maKhuyenMai);
        }

        return false;
    }

    public static bool ThuTachSoDiemQuyDoi(string? maChienLuoc, out int soDiemQuyDoi)
    {
        soDiemQuyDoi = 0;
        if (string.IsNullOrWhiteSpace(maChienLuoc)) return false;

        const string tienTo = "POINTS:";
        string daCat = maChienLuoc.Trim();
        if (!daCat.StartsWith(tienTo, StringComparison.OrdinalIgnoreCase)) return false;

        string chuoiDiem = daCat[tienTo.Length..].Trim();
        return int.TryParse(chuoiDiem, out soDiemQuyDoi) && soDiemQuyDoi > 0;
    }

    private static bool KhopPhamVi(KhuyenMai khuyenMai, ThongTinTomTatThuocDto thuoc)
    {
        return khuyenMai.PhamViApDung switch
        {
            PhamViApDungKhuyenMai.TheoThuoc => thuoc.IdThuoc == khuyenMai.IdThuocApDung,
            _ => false
        };
    }

    private static void ApDungGiamGiaQuyDoiDiem(
        int soDiemQuyDoi,
        HoaDon hoaDon,
        KhachHang? khachHang,
        ICungCapCauHinhHeThong? cungCapCauHinh,
        DateTime ngayBan)
    {
        if (khachHang is null)
        {
            throw new NgoaiLeQuyTacNghiepVu("Vui lòng chọn khách hàng thành viên để sử dụng điểm tích lũy.");
        }

        if (soDiemQuyDoi > khachHang.DiemTichLuy)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Khách hàng chỉ có {khachHang.DiemTichLuy:#,##0} điểm, không đủ để đổi {soDiemQuyDoi:#,##0} điểm.");
        }

        decimal giaTriMotDiem = cungCapCauHinh?.HienTai.GiaTriQuyDoiMotDiem ?? CauHinhNghiepVuHeThong.MacDinhGiaTriQuyDoiMotDiem;
        int phanTramToiDa = cungCapCauHinh?.HienTai.PhanTramDoiDiemToiDa ?? CauHinhNghiepVuHeThong.MacDinhPhanTramDoiDiemToiDa;

        if (giaTriMotDiem <= 0m)
        {
            throw new NgoaiLeQuyTacNghiepVu("Cấu hình giá trị quy đổi một điểm phải lớn hơn 0.");
        }

        if (phanTramToiDa < 0 || phanTramToiDa > 100)
        {
            throw new NgoaiLeQuyTacNghiepVu("Cấu hình phần trăm đổi điểm tối đa phải nằm trong khoảng [0, 100].");
        }

        decimal soTienQuyDoi = soDiemQuyDoi * giaTriMotDiem;
        decimal hanMucToiDa = decimal.Floor(hoaDon.TamTinh * phanTramToiDa / 100m);

        if (soTienQuyDoi > hanMucToiDa)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Số tiền quy đổi điểm ({soTienQuyDoi:#,##0} đ) vượt quá hạn mức tối đa {phanTramToiDa}% giá trị đơn hàng ({hanMucToiDa:#,##0} đ).");
        }

        if (soTienQuyDoi > hoaDon.TamTinh)
        {
            throw new NgoaiLeQuyTacNghiepVu("Số tiền quy đổi điểm không được vượt quá tạm tính hóa đơn.");
        }

        khachHang.TruDiem(soDiemQuyDoi, ngayBan);
        hoaDon.ApDungSoTienGiam(soTienQuyDoi, $"POINTS:{soDiemQuyDoi}", ngayBan);
    }

    private static void ApDungGiamGiaThuCong(
        decimal soTienGiamThuCong,
        HoaDon hoaDon,
        INguoiDungHienTai nguoiDungHienTai,
        ICungCapCauHinhHeThong? cungCapCauHinh,
        DateTime ngayBan)
    {
        bool choPhepNhanVien = cungCapCauHinh?.HienTai.ChoPhepNhanVienGiamGiaThuCong
            ?? CauHinhNghiepVuHeThong.MacDinhChoPhepNhanVienGiamGiaThuCong;

        if (nguoiDungHienTai.VaiTro != VaiTroNguoiDung.QuanTriVien && !choPhepNhanVien)
        {
            throw new NgoaiLeKhongCoQuyenTruyCap(
                [VaiTroNguoiDung.QuanTriVien],
                nguoiDungHienTai.VaiTro,
                "Cấu hình hệ thống hiện không cho phép nhân viên tự giảm giá tay tại quầy POS.");
        }

        if (soTienGiamThuCong > hoaDon.TamTinh)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Số tiền giảm giá tay ({soTienGiamThuCong:#,##0} đ) không được vượt quá tạm tính ({hoaDon.TamTinh:#,##0} đ).");
        }

        hoaDon.ApDungSoTienGiam(soTienGiamThuCong, "MANUAL", ngayBan);
    }
}
