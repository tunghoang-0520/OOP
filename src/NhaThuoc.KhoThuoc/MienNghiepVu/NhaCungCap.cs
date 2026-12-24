using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KhoThuoc.MienNghiepVu;

/// <summary>
/// Thực thể Nhà cung cấp kế thừa DoiTuongNguoiCoSo (cây kế thừa LSP #2) và quản lý công nợ.
/// </summary>
public sealed class NhaCungCap : DoiTuongNguoiCoSo
{
    public string MaNhaCungCap => MaDoiTuong;
    public string TenNhaCungCap => HoTen;
    public string? MaSoThue { get; private set; }
    public string? NguoiLienHe { get; private set; }
    public int HanThanhToanNgay { get; private set; }
    public decimal CongNoHienTai { get; private set; }

    public NhaCungCap(
        string maNhaCungCap,
        string tenNhaCungCap,
        string? maSoThue = null,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        decimal congNoHienTai = 0m,
        bool dangHoatDong = true,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null,
        string? nguoiLienHe = null,
        int hanThanhToanNgay = 30)
        : base(maNhaCungCap, tenNhaCungCap, soDienThoai, email, diaChi, dangHoatDong, id, ngayTao, ngayCapNhat)
    {
        if (congNoHienTai < 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Công nợ nhà cung cấp không được âm.");
        }

        if (hanThanhToanNgay < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số ngày công nợ không được âm.");
        }

        MaSoThue = string.IsNullOrWhiteSpace(maSoThue) ? null : maSoThue.Trim();
        NguoiLienHe = string.IsNullOrWhiteSpace(nguoiLienHe) ? null : nguoiLienHe.Trim();
        HanThanhToanNgay = hanThanhToanNgay;
        CongNoHienTai = congNoHienTai;
    }

    public void CapNhatHoSo(
        string tenNhaCungCap,
        string? maSoThue,
        string? soDienThoai,
        string? email,
        string? diaChi,
        string? nguoiLienHe = null,
        int hanThanhToanNgay = 30,
        DateTime? thoiDiemHienTai = null)
    {
        if (hanThanhToanNgay < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số ngày công nợ không được âm.");
        }

        CapNhatThongTinLienHe(tenNhaCungCap, soDienThoai, email, diaChi, thoiDiemHienTai);
        MaSoThue = string.IsNullOrWhiteSpace(maSoThue) ? null : maSoThue.Trim();
        NguoiLienHe = string.IsNullOrWhiteSpace(nguoiLienHe) ? null : nguoiLienHe.Trim();
        HanThanhToanNgay = hanThanhToanNgay;
    }

    /// <summary>
    /// Tăng công nợ khi duyệt phiếu nhập kho (BR02).
    /// </summary>
    public void TangCongNo(decimal soTien, DateTime? thoiDiemHienTai = null)
    {
        if (soTien <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền tăng công nợ phải lớn hơn 0.");
        }

        CongNoHienTai += soTien;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    /// <summary>
    /// Giảm công nợ khi thanh toán hoặc hủy phiếu nhập chưa xuất kho (BR02).
    /// </summary>
    public void GiamCongNo(decimal soTien, DateTime? thoiDiemHienTai = null)
    {
        if (soTien <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Số tiền giảm công nợ phải lớn hơn 0.");
        }

        if (soTien > CongNoHienTai)
        {
            throw new NgoaiLeQuyTacNghiepVu(
                $"Số tiền giảm công nợ ({soTien:#,##0} VNĐ) vượt quá công nợ hiện tại ({CongNoHienTai:#,##0} VNĐ) của {TenNhaCungCap}.");
        }

        CongNoHienTai -= soTien;
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public override string LayHoSoHienThi()
    {
        var trangThai = DangHoatDong ? "Hoạt động" : "Ngừng hợp tác";
        return $"[Nhà cung cấp] {MaNhaCungCap} - {TenNhaCungCap} | Công nợ: {CongNoHienTai:#,##0} VNĐ | {trangThai}";
    }

    public override string LayTomTatLienHe()
    {
        return $"{base.LayTomTatLienHe()} | MST: {MaSoThue ?? "Chưa cập nhật"} | Công nợ: {CongNoHienTai:#,##0} VNĐ";
    }
}
