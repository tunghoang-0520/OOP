using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Bản ghi tóm tắt phục vụ kiểm toán đa hình chứng từ xuyên phân hệ (Cross-Module LSP).
/// </summary>
public sealed record TomTatSoCaiChungTu(
    string MaLoaiChungTu,
    string MaChungTu,
    DateTime NgayLap,
    TrangThaiChungTu TrangThai,
    decimal TongTien,
    int SoDongChiTiet,
    string GhiChuTomTat);

/// <summary>
/// Lớp cha trừu tượng dùng chung cho mọi chứng từ (Phiếu nhập, Xuất hủy, Phiếu thanh toán công nợ NCC, Hóa đơn, Đổi trả).
/// Bảo đảm Liskov Substitution Principle xuyên phân hệ TV1 ↔ TV2.
/// </summary>
public abstract class ChungTuCoSo : ThucTheCoSo
{
    public string MaChungTu { get; protected set; }
    public DateTime NgayLap { get; protected set; }
    public int IdNguoiLap { get; protected set; }
    public TrangThaiChungTu TrangThai { get; protected set; }
    public string? GhiChu { get; protected set; }

    protected ChungTuCoSo(
        string maChungTu,
        DateTime ngayLap,
        int idNguoiLap,
        TrangThaiChungTu trangThai = TrangThaiChungTu.Nhap,
        string? ghiChu = null,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (string.IsNullOrWhiteSpace(maChungTu))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã chứng từ không được để trống.");
        }

        if (ngayLap == default)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngày lập chứng từ không hợp lệ.");
        }

        if (idNguoiLap <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Người lập chứng từ phải lớn hơn 0.");
        }

        MaChungTu = maChungTu.Trim();
        NgayLap = ngayLap;
        IdNguoiLap = idNguoiLap;
        TrangThai = trangThai;
        GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
    }

    /// <summary>
    /// Kiểm tra tiền điều kiện chuyển trạng thái chứng từ (State Guard).
    /// </summary>
    protected void DamBaoTrangThai(TrangThaiChungTu trangThaiMongDoi, string tenHanhDong)
    {
        if (TrangThai != trangThaiMongDoi)
        {
            throw new NgoaiLeChuyenTrangThaiKhongHopLe(
                TrangThai.ToString(),
                tenHanhDong,
                $"Không thể thực hiện '{tenHanhDong}' khi chứng từ {MaChungTu} đang ở trạng thái {TrangThai} (yêu cầu {trangThaiMongDoi}).");
        }
    }

    public void CapNhatGhiChu(string? ghiChu, DateTime? thoiDiemHienTai = null)
    {
        GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
        DanhDauCapNhat(thoiDiemHienTai);
    }

    public abstract string MaLoaiChungTu { get; }
    public abstract decimal TinhTongTien();
    public abstract void KiemTraBatBienNghiepVu();
    public abstract TomTatSoCaiChungTu LayTomTatSoCai();
}
