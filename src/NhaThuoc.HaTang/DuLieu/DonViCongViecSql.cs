using System.Data;
using Microsoft.Data.SqlClient;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.HaTang.DuLieu;

/// <summary>
/// Thực thi Unit of Work quản lý 1 SqlConnection + 1 SqlTransaction xuyên bảng TV1 ↔ TV2 (ACID).
/// </summary>
public sealed class DonViCongViecSql : IDonViCongViec, IDangKySauCommit
{
    private readonly NhaMayKetNoiSql _nhaMayKetNoi;
    private readonly List<Action> _cacHanhDongSauCommit = [];
    private SqlConnection? _ketNoi;
    private SqlTransaction? _giaoDich;
    private bool _daGiaiPhong;

    public bool DangCoGiaoDich => _giaoDich is not null;

    public DonViCongViecSql(NhaMayKetNoiSql nhaMayKetNoi)
    {
        ArgumentNullException.ThrowIfNull(nhaMayKetNoi);
        _nhaMayKetNoi = nhaMayKetNoi;
    }

    internal SqlConnection DamBaoMoKetNoi()
    {
        KiemTraDaGiaiPhong();

        try
        {
            if (_ketNoi is null)
            {
                _ketNoi = _nhaMayKetNoi.TaoKetNoi();
            }

            if (_ketNoi.State == ConnectionState.Broken)
            {
                _ketNoi.Close();
            }

            if (_ketNoi.State != ConnectionState.Open)
            {
                _ketNoi.Open();
            }

            return _ketNoi;
        }
        catch (SqlException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Không thể mở kết nối tới SQL Server: {ngoaiLe.Message}", ngoaiLe);
        }
    }

    internal SqlTransaction? GiaoDichHienTai
    {
        get
        {
            KiemTraDaGiaiPhong();
            return _giaoDich;
        }
    }

    internal SqlCommand TaoLenh(string cauLenhSql)
    {
        var ketNoi = DamBaoMoKetNoi();
        var lenhSql = ketNoi.CreateCommand();
        lenhSql.CommandText = cauLenhSql;
        lenhSql.CommandTimeout = _nhaMayKetNoi.ThoiGianChoLenhGiay;
        lenhSql.Transaction = _giaoDich;
        return lenhSql;
    }

    public void BatDauGiaoDich()
    {
        KiemTraDaGiaiPhong();

        if (_giaoDich is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu("Đã tồn tại một giao dịch CSDL đang mở trong UnitOfWork.");
        }

        try
        {
            var ketNoi = DamBaoMoKetNoi();
            _giaoDich = ketNoi.BeginTransaction();
            _cacHanhDongSauCommit.Clear();
        }
        catch (SqlException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Không thể bắt đầu giao dịch CSDL: {ngoaiLe.Message}", ngoaiLe);
        }
    }

    public void DangKySauCommit(Action hanhDong)
    {
        ArgumentNullException.ThrowIfNull(hanhDong);
        KiemTraDaGiaiPhong();

        if (_giaoDich is not null)
        {
            _cacHanhDongSauCommit.Add(hanhDong);
        }
        else
        {
            hanhDong();
        }
    }

    public void XacNhanGiaoDich()
    {
        KiemTraDaGiaiPhong();

        if (_giaoDich is null)
        {
            throw new NgoaiLeQuyTacNghiepVu("Không có giao dịch CSDL nào đang mở để Commit.");
        }

        List<Action> danhSachCanChay = [];
        bool daXacNhan = false;

        try
        {
            _giaoDich.Commit();
            daXacNhan = true;

            if (_cacHanhDongSauCommit.Count > 0)
            {
                danhSachCanChay.AddRange(_cacHanhDongSauCommit);
            }
        }
        catch (SqlException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Lỗi khi xác nhận (Commit) giao dịch CSDL: {ngoaiLe.Message}", ngoaiLe);
        }
        finally
        {
            _cacHanhDongSauCommit.Clear();
            _giaoDich.Dispose();
            _giaoDich = null;
        }

        if (daXacNhan)
        {
            foreach (Action hanhDong in danhSachCanChay)
            {
                hanhDong();
            }
        }
    }

    public void HoanTacGiaoDich()
    {
        KiemTraDaGiaiPhong();

        if (_giaoDich is null)
        {
            _cacHanhDongSauCommit.Clear();
            return;
        }

        try
        {
            if (_giaoDich.Connection is not null)
            {
                _giaoDich.Rollback();
            }
        }
        catch (SqlException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Lỗi khi hoàn tác (Rollback) giao dịch CSDL: {ngoaiLe.Message}", ngoaiLe);
        }
        finally
        {
            _cacHanhDongSauCommit.Clear();
            _giaoDich.Dispose();
            _giaoDich = null;
        }
    }

    public void Dispose()
    {
        if (_daGiaiPhong)
        {
            return;
        }

        _cacHanhDongSauCommit.Clear();

        _giaoDich?.Dispose();
        _giaoDich = null;

        _ketNoi?.Dispose();
        _ketNoi = null;

        _daGiaiPhong = true;
    }

    private void KiemTraDaGiaiPhong()
    {
        ObjectDisposedException.ThrowIf(_daGiaiPhong, this);
    }
}
