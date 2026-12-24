using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

public sealed partial class DichVuXuatHuy
{
    public KetQuaDanhGiaKiemKe DanhGiaKiemKeKho(
        IReadOnlyList<DongNhapKiemKeKho> danhSachNhap,
        DateTime? ngayThamChieu = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(danhSachNhap);

        if (danhSachNhap.Count == 0) throw new NgoaiLeDuLieuKhongHopLe("Danh sách lô kiểm kê không được để trống.");

        DateTime ngayGoc = (ngayThamChieu ?? DateTime.Today).Date;
        Dictionary<int, DongBaoCaoLoTonKho> soSachTheoId = LayCacLoCoTheXuatHuy().ToDictionary(dong => dong.IdLoThuoc);
        var tapIdDaXet = new HashSet<int>();
        var danhSachMuc = new List<MucChenhLechKiemKe>(danhSachNhap.Count);

        int soKhop = 0, soThieu = 0, soThua = 0, soHetHan = 0, tongDonViThieu = 0;
        decimal tongThietHaiThieu = 0m;

        foreach (DongNhapKiemKeKho dongNhap in danhSachNhap)
        {
            if (dongNhap.IdLoThuoc <= 0) throw new NgoaiLeDuLieuKhongHopLe("Mã lô kiểm kê phải lớn hơn 0.");
            if (dongNhap.SoLuongThucTe < 0) throw new NgoaiLeDuLieuKhongHopLe($"Tồn thực tế của lô #{dongNhap.IdLoThuoc} không được âm.");
            if (!tapIdDaXet.Add(dongNhap.IdLoThuoc)) throw new NgoaiLeDuLieuKhongHopLe($"Lô thuốc #{dongNhap.IdLoThuoc} bị trùng lặp trong bảng kiểm kê.");

            if (!soSachTheoId.TryGetValue(dongNhap.IdLoThuoc, out DongBaoCaoLoTonKho? dongSoSach))
            {
                throw new NgoaiLeQuyTacNghiepVu($"Không tìm thấy lô thuốc khả dụng #{dongNhap.IdLoThuoc} để kiểm kê.");
            }

            int chenhLech = dongNhap.SoLuongThucTe - dongSoSach.SoLuongTon;
            bool daHetHan = dongSoSach.HanSuDung.Date <= ngayGoc;
            int deXuatXuatHuy = daHetHan ? dongSoSach.SoLuongTon : (chenhLech < 0 ? -chenhLech : 0);
            decimal thietHaiThieu = deXuatXuatHuy * dongSoSach.GiaVonLichSu;

            string nhanTrangThai;
            if (daHetHan) { nhanTrangThai = "Hết hạn (cần hủy)"; soHetHan++; }
            else if (chenhLech < 0) { nhanTrangThai = "Thiếu hụt / hỏng"; soThieu++; }
            else if (chenhLech > 0) { nhanTrangThai = "Thừa kiểm kê"; soThua++; }
            else { nhanTrangThai = "Khớp sổ sách"; soKhop++; }

            if (chenhLech < 0) tongDonViThieu += -chenhLech;
            tongThietHaiThieu += thietHaiThieu;

            danhSachMuc.Add(new MucChenhLechKiemKe(
                dongSoSach.IdLoThuoc,
                dongSoSach.MaThuoc,
                dongSoSach.TenThuoc,
                dongSoSach.SoLo,
                dongSoSach.HanSuDung,
                dongSoSach.SoLuongTon,
                dongNhap.SoLuongThucTe,
                chenhLech,
                dongSoSach.GiaVonLichSu,
                thietHaiThieu,
                daHetHan,
                deXuatXuatHuy,
                nhanTrangThai,
                string.IsNullOrWhiteSpace(dongNhap.GhiChu) ? null : dongNhap.GhiChu.Trim()));
        }

        return new KetQuaDanhGiaKiemKe(
            ngayGoc,
            danhSachMuc.Count,
            soKhop,
            soThieu,
            soThua,
            soHetHan,
            tongDonViThieu,
            tongThietHaiThieu,
            danhSachMuc.AsReadOnly());
    }
}
