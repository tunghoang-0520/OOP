using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.DungChung.NgoaiLe;

/// <summary>
/// Loi du lieu dau vao khong hop le tai tang Domain/Service (Validation lop 2).
/// </summary>
public sealed class NgoaiLeDuLieuKhongHopLe : NgoaiLeNghiepVuNhaThuoc
{
    public NgoaiLeDuLieuKhongHopLe(string thongBao)
        : base("VALIDATION_ERROR", thongBao)
    {
    }
}

/// <summary>
/// Loi vi pham quy tac nghiep vu chung (BR01–BR15).
/// </summary>
public sealed class NgoaiLeQuyTacNghiepVu : NgoaiLeNghiepVuNhaThuoc
{
    public NgoaiLeQuyTacNghiepVu(string thongBao)
        : base("BUSINESS_RULE_VIOLATION", thongBao)
    {
    }
}

/// <summary>
/// Loi chuyen trang thai chung tu/lo khong hop le (State Guard).
/// </summary>
public sealed class NgoaiLeChuyenTrangThaiKhongHopLe : NgoaiLeNghiepVuNhaThuoc
{
    public string TrangThaiHienTai { get; }
    public string TrangThaiMucTieu { get; }

    public NgoaiLeChuyenTrangThaiKhongHopLe(string trangThaiHienTai, string trangThaiMucTieu, string thongBao)
        : base("INVALID_STATE_TRANSITION", thongBao)
    {
        TrangThaiHienTai = trangThaiHienTai;
        TrangThaiMucTieu = trangThaiMucTieu;
    }
}

/// <summary>
/// Loi khong du ton kho kha dung theo phan bo FEFO (BR03).
/// </summary>
public sealed class NgoaiLeKhongDuTonKho : NgoaiLeNghiepVuNhaThuoc
{
    public int IdThuoc { get; }
    public int SoLuongYeuCau { get; }
    public int SoLuongKhaDung { get; }

    public NgoaiLeKhongDuTonKho(int idThuoc, int soLuongYeuCau, int soLuongKhaDung, string? thongBao = null)
        : base(
            "INSUFFICIENT_STOCK",
            thongBao ?? $"Thuốc mã #{idThuoc} không đủ tồn kho khả dụng (yêu cầu: {soLuongYeuCau}, khả dụng: {soLuongKhaDung}).")
    {
        IdThuoc = idThuoc;
        SoLuongYeuCau = soLuongYeuCau;
        SoLuongKhaDung = soLuongKhaDung;
    }
}

/// <summary>
/// Loi vi pham phan quyen RBAC tai tang Service.
/// </summary>
public sealed class NgoaiLeKhongCoQuyenTruyCap : NgoaiLeNghiepVuNhaThuoc
{
    public IReadOnlyList<VaiTroNguoiDung> CacVaiTroYeuCau { get; }
    public VaiTroNguoiDung? VaiTroThucTe { get; }

    public NgoaiLeKhongCoQuyenTruyCap(
        IReadOnlyList<VaiTroNguoiDung> cacVaiTroYeuCau,
        VaiTroNguoiDung? vaiTroThucTe,
        string? thongBao = null)
        : base(
            "UNAUTHORIZED_ACCESS",
            thongBao ?? $"Vai trò hiện tại ({vaiTroThucTe?.ToString() ?? "Chưa đăng nhập"}) không có quyền thực hiện thao tác này.")
    {
        CacVaiTroYeuCau = cacVaiTroYeuCau ?? Array.Empty<VaiTroNguoiDung>();
        VaiTroThucTe = vaiTroThucTe;
    }
}

/// <summary>
/// Loi truy cap co so du lieu hoac ha tang luu tru.
/// </summary>
public sealed class NgoaiLeTruyCapDuLieu : NgoaiLeNghiepVuNhaThuoc
{
    public NgoaiLeTruyCapDuLieu(string thongBao, Exception? ngoaiLeTrong = null)
        : base("DATA_ACCESS_ERROR", thongBao, ngoaiLeTrong)
    {
    }
}
