using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Thực thể Lô thuốc theo dõi hạn sử dụng (FEFO), tồn kho thực tế và giá nhập lịch sử.
/// </summary>
public sealed class LoThuoc : ThucTheCoSo
{
    public int IdThuoc { get; private set; }
    public int IdPhieuNhap { get; private set; }
    public string SoLo { get; private set; }
    public DateTime NgaySanXuat { get; private set; }
    public DateTime HanSuDung { get; private set; }
    public int SoLuongNhapBanDau { get; private set; }
    public int SoLuongTon { get; private set; }
    public decimal GiaVonLichSu { get; private set; }
    public TrangThaiLoThuoc TrangThai { get; private set; }

    public LoThuoc(
        int idThuoc,
        int idPhieuNhap,
        string soLo,
        DateTime ngaySanXuat,
        DateTime hanSuDung,
        int soLuongNhapBanDau,
        int soLuongTon,
        decimal giaVonLichSu,
        TrangThaiLoThuoc trangThai = TrangThaiLoThuoc.DangBan,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc của lô phải lớn hơn 0.");
        }

        if (idPhieuNhap < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã phiếu nhập của lô không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(soLo))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lô thuốc không được để trống.");
        }

        if (ngaySanXuat == default || hanSuDung == default || hanSuDung.Date <= ngaySanXuat.Date)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Hạn sử dụng phải lớn hơn ngày sản xuất.");
        }

        if (soLuongNhapBanDau <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng nhập ban đầu của lô phải lớn hơn 0.");
        }

        if (soLuongTon < 0 || soLuongTon > soLuongNhapBanDau)
        {
            throw new NgoaiLeDuLieuKhongHopLe(
                $"Số lượng tồn ({soLuongTon}) phải nằm trong khoảng [0, {soLuongNhapBanDau}].");
        }

        if (giaVonLichSu <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giá nhập lịch sử của lô phải lớn hơn 0.");
        }

        if (!Enum.IsDefined(typeof(TrangThaiLoThuoc), trangThai))
        {
            throw new NgoaiLeDuLieuKhongHopLe($"Trạng thái lô '{trangThai}' không hợp lệ.");
        }

        IdThuoc = idThuoc;
        IdPhieuNhap = idPhieuNhap;
        SoLo = soLo.Trim();
        NgaySanXuat = ngaySanXuat.Date;
        HanSuDung = hanSuDung.Date;
        SoLuongNhapBanDau = soLuongNhapBanDau;
        SoLuongTon = soLuongTon;
        GiaVonLichSu = giaVonLichSu;
        TrangThai = trangThai;
    }

    public bool DaHetHanTai(DateTime ngayThamChieu) => HanSuDung.Date <= ngayThamChieu.Date;

    public bool CanHanTai(DateTime ngayThamChieu, int soNgayCanhBao = 30)
    {
        if (soNgayCanhBao <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số ngày cảnh báo cận date phải lớn hơn 0.");
        }

        return TrangThai == TrangThaiLoThuoc.DangBan
            && SoLuongTon > 0
            && HanSuDung.Date > ngayThamChieu.Date
            && HanSuDung.Date <= ngayThamChieu.Date.AddDays(soNgayCanhBao);
    }

    public bool DuocPhepBanTai(DateTime ngayBan)
    {
        return TrangThai == TrangThaiLoThuoc.DangBan
            && SoLuongTon > 0
            && !DaHetHanTai(ngayBan);
    }

    public bool CoTheHuyPhieuNhap() => TrangThai == TrangThaiLoThuoc.DangBan && SoLuongTon == SoLuongNhapBanDau;

    public decimal TinhGiaTriTonConLai() => SoLuongTon * GiaVonLichSu;

    /// <summary>
    /// Xuất trừ tồn kho lô theo quy tắc FEFO (BR03).
    /// </summary>
    public void TruTonKho(int soLuong, DateTime ngayBan, DateTime? thoiDiemHienTai = null)
    {
        if (soLuong <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng xuất kho phải lớn hơn 0.");
        }

        if (TrangThai == TrangThaiLoThuoc.DaHuy || TrangThai == TrangThaiLoThuoc.HetHan)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                "TruTonKho",
                $"Lô thuốc {SoLo} đang ở trạng thái {TrangThai}, không thể xuất bán.");
        }

        if (DaHetHanTai(ngayBan))
        {
            TrangThai = TrangThaiLoThuoc.HetHan;
            DanhDauCapNhat(thoiDiemHienTai);
            throw new NgoaiLeQuyTacNghiepVu(
                $"Lô thuốc {SoLo} đã hết hạn sử dụng ({HanSuDung:dd/MM/yyyy}), bị chặn xuất bán theo BR03.");
        }

        if (TrangThai != TrangThaiLoThuoc.DangBan)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                "TruTonKho",
                $"Lô thuốc {SoLo} đang ở trạng thái {TrangThai}, không đủ điều kiện xuất.");
        }

        if (SoLuongTon < soLuong)
        {
            throw new NgoaiLeKhongDuTonKho(IdThuoc, soLuong, SoLuongTon);
        }

        SoLuongTon -= soLuong;
        if (SoLuongTon == 0)
        {
            TrangThai = TrangThaiLoThuoc.HetTon;
        }

        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Hoàn trả tồn kho về đúng lô ban đầu khi hủy hóa đơn (BR05).
    /// </summary>
    public void HoanTonKho(int soLuong, DateTime? thoiDiemHienTai = null)
    {
        if (soLuong <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng hoàn kho phải lớn hơn 0.");
        }

        if (TrangThai == TrangThaiLoThuoc.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                TrangThaiLoThuoc.DangBan.ToString(),
                $"Lô thuốc {SoLo} đã xuất hủy (DaHuy), không thể hoàn tồn kho (BR05).");
        }

        if (soLuong > SoLuongNhapBanDau - SoLuongTon)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Không thể hoàn {soLuong} đơn vị vào lô {SoLo}: vượt quá số lượng nhập ban đầu ({SoLuongNhapBanDau}) (BR05).");
        }

        SoLuongTon += soLuong;
        if (TrangThai == TrangThaiLoThuoc.HetTon && SoLuongTon > 0)
        {
            TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
                ? TrangThaiLoThuoc.HetHan
                : TrangThaiLoThuoc.DangBan;
        }

        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Trừ ngược tồn kho trên đúng lô đã hoàn trước đó khi Admin hủy phiếu đổi trả (BR15).
    /// </summary>
    public void TruNguocTonDaHoan(int soLuong, DateTime? thoiDiemHienTai = null)
    {
        if (soLuong <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng trừ ngược tồn kho phải lớn hơn 0.");
        }

        if (TrangThai == TrangThaiLoThuoc.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                "TruNguocTonDaHoan",
                $"Lô thuốc {SoLo} đã xuất hủy (DaHuy), không thể trừ ngược tồn kho khi hủy phiếu đổi trả (BR15).");
        }

        if (SoLuongTon < soLuong)
        {
            throw new NgoaiLeKhongDuTonKho(
                IdThuoc,
                soLuong,
                SoLuongTon,
                $"Không đủ tồn kho tại lô {SoLo} (còn {SoLuongTon}, cần trừ ngược {soLuong}) để hủy phiếu đổi trả (BR15).");
        }

        SoLuongTon -= soLuong;
        if (SoLuongTon == 0 && TrangThai == TrangThaiLoThuoc.DangBan)
        {
            TrangThai = TrangThaiLoThuoc.HetTon;
        }

        DanhDauCapNhat(thoiDiemHienTai);
    }

    public void DanhDauHetHan(DateTime ngayThamChieu, DateTime? thoiDiemHienTai = null)
    {
        if (TrangThai == TrangThaiLoThuoc.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                TrangThaiLoThuoc.HetHan.ToString(),
                $"Lô thuốc {SoLo} đã xuất hủy, không thể đánh dấu hết hạn.");
        }

        if (!DaHetHanTai(ngayThamChieu))
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Lô thuốc {SoLo} có hạn sử dụng {HanSuDung:dd/MM/yyyy}, chưa quá hạn tại ngày {ngayThamChieu:dd/MM/yyyy}.");
        }

        TrangThai = TrangThaiLoThuoc.HetHan;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Xuất hủy tồn kho lô quá hạn/hỏng (BR04).
    /// </summary>
    public void XuatHuyTonKho(int soLuongXuatHuy, DateTime? thoiDiemHienTai = null)
    {
        if (soLuongXuatHuy <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng xuất hủy phải lớn hơn 0.");
        }

        if (TrangThai == TrangThaiLoThuoc.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                TrangThaiLoThuoc.DaHuy.ToString(),
                $"Lô thuốc {SoLo} đã xuất hủy trước đó.");
        }

        if (soLuongXuatHuy > SoLuongTon)
        {
            throw new NgoaiLeKhongDuTonKho(
                IdThuoc,
                soLuongXuatHuy,
                SoLuongTon,
                $"Số lượng hủy ({soLuongXuatHuy}) vượt quá tồn hiện tại ({SoLuongTon}) của lô {SoLo}.");
        }

        SoLuongTon -= soLuongXuatHuy;
        if (SoLuongTon == 0)
        {
            TrangThai = TrangThaiLoThuoc.DaHuy;
        }

        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Điều chỉnh tồn kho thực tế sau kiểm kê (BFD 3.3).
    /// </summary>
    public void DieuChinhSoLuongTon(int soLuongThucTe, DateTime? thoiDiemHienTai = null)
    {
        if (soLuongThucTe < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số lượng tồn thực tế sau kiểm kê không được âm.");
        }

        if (TrangThai == TrangThaiLoThuoc.DaHuy)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                "DieuChinhSoLuongTon",
                $"Lô thuốc {SoLo} đã xuất hủy (DaHuy), không thể cân bằng tồn kho.");
        }

        if (soLuongThucTe > SoLuongNhapBanDau)
        {
            SoLuongNhapBanDau = soLuongThucTe;
        }

        SoLuongTon = soLuongThucTe;
        if (TrangThai != TrangThaiLoThuoc.HetHan)
        {
            if (soLuongThucTe == 0)
            {
                TrangThai = TrangThaiLoThuoc.HetTon;
            }
            else
            {
                TrangThai = DaHetHanTai(thoiDiemHienTai ?? DateTime.Today)
                    ? TrangThaiLoThuoc.HetHan
                    : TrangThaiLoThuoc.DangBan;
            }
        }

        DanhDauCapNhat(thoiDiemHienTai);
    }

    internal void DanhDauHuyDoPhieuNhap(DateTime? thoiDiemHienTai = null)
    {
        if (!CoTheHuyPhieuNhap())
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Lô thuốc {SoLo} đã phát sinh giao dịch xuất/hủy nên không thể hủy phiếu nhập (BR02).");
        }

        SoLuongTon = 0;
        TrangThai = TrangThaiLoThuoc.DaHuy;
        DanhDauCapNhat(thoiDiemHienTai);
    }
}
