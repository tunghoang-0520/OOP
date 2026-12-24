using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.DungChung.MienNghiepVu;

/// <summary>
/// Lớp cơ sở cho mọi thực thể miền có định danh và dấu thời gian.
/// </summary>
public abstract class ThucTheCoSo
{
    public int Id { get; protected set; }
    public DateTime NgayTao { get; protected set; }
    public DateTime? NgayCapNhat { get; protected set; }

    protected ThucTheCoSo(int id = 0, DateTime? ngayTao = null, DateTime? ngayCapNhat = null)
    {
        if (id < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Mã định danh thực thể không được âm.");
        }

        Id = id;
        NgayTao = ngayTao ?? DateTime.Now;
        NgayCapNhat = ngayCapNhat;
    }

    /// <summary>
    /// Gán Id sau khi lưu mới vào CSDL.
    /// </summary>
    public void GanId(int id)
    {
        if (id <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Id gán cho thực thể phải lớn hơn 0.");
        }

        if (Id > 0 && Id != id)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Không thể ghi đè Id hiện tại ({Id}) bằng Id mới ({id}).");
        }

        Id = id;
    }

    public void DanhDauCapNhat(DateTime? thoiDiemHienTai = null)
    {
        NgayCapNhat = thoiDiemHienTai ?? DateTime.Now;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not ThucTheCoSo thucTheKhac || GetType() != thucTheKhac.GetType())
        {
            return false;
        }

        if (ReferenceEquals(this, thucTheKhac))
        {
            return true;
        }

        return Id > 0 && thucTheKhac.Id > 0 && Id == thucTheKhac.Id;
    }

    public override int GetHashCode()
    {
        return Id > 0 ? HashCode.Combine(GetType(), Id) : base.GetHashCode();
    }
}
