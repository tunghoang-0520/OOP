using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Quy đổi đơn vị tính đa cấp cho từng thuốc (VD: 1 Hộp = 10 Vỉ = 100 Viên).
/// </summary>
public sealed class QuyDoiDonViThuoc : ThucTheCoSo
{
    public int IdThuoc { get; private set; }
    public string TenDonVi { get; private set; }
    public int HeSoQuyDoi { get; private set; }
    public decimal GiaBan { get; private set; }
    public bool LaDonViCoSo { get; private set; }
    public int ThuTuHienThi { get; private set; }

    public QuyDoiDonViThuoc(
        int idThuoc,
        string tenDonVi,
        int heSoQuyDoi,
        decimal giaBan,
        bool laDonViCoSo = false,
        int thuTuHienThi = 0,
        int id = 0,
        DateTime? ngayTao = null,
        DateTime? ngayCapNhat = null)
        : base(id, ngayTao, ngayCapNhat)
    {
        if (idThuoc <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã thuốc quy đổi đơn vị phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(tenDonVi))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên đơn vị tính quy đổi không được để trống.");
        }

        string tenDonViDaCat = tenDonVi.Trim();
        if (tenDonViDaCat.Length > 30)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Tên đơn vị tính quy đổi không được vượt quá 30 ký tự.");
        }

        if (heSoQuyDoi < 1)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Hệ số quy đổi ra đơn vị cơ bản phải lớn hơn hoặc bằng 1.");
        }

        if (laDonViCoSo && heSoQuyDoi != 1)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đơn vị cơ bản phải có hệ số quy đổi bằng 1.");
        }

        if (giaBan <= 0m)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Giá bán của đơn vị quy đổi phải lớn hơn 0.");
        }

        IdThuoc = idThuoc;
        TenDonVi = tenDonViDaCat;
        HeSoQuyDoi = heSoQuyDoi;
        GiaBan = giaBan;
        LaDonViCoSo = laDonViCoSo;
        ThuTuHienThi = thuTuHienThi;
    }
}
