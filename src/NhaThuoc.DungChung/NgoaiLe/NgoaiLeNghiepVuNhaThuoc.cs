namespace NhaThuoc.DungChung.NgoaiLe;

/// <summary>
/// Lop goc thong nhat cho toan bo ngoai le nghiep vu va ha tang trong he thong.
/// </summary>
public abstract class NgoaiLeNghiepVuNhaThuoc : Exception
{
    public string MaLoi { get; }

    protected NgoaiLeNghiepVuNhaThuoc(string maLoi, string thongBao, Exception? ngoaiLeTrong = null)
        : base(thongBao, ngoaiLeTrong)
    {
        MaLoi = string.IsNullOrWhiteSpace(maLoi) ? "PHARMACY_ERROR" : maLoi;
    }
}
