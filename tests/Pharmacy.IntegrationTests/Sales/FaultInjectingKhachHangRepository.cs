using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.IntegrationTests.Sales;

/// <summary>
/// GoF Decorator bọc IKhachHangRepository thật (SqlKhachHangRepository) để tiêm lỗi DataAccessException
/// có chủ đích tại bước cuối UpdateLoyalty (sau khi TV1 đã trừ/hoàn LoThuoc và TV2 đã ghi HoaDon trong cùng SqlTransaction).
/// Dùng kiểm chứng ACID Rollback xuyên phân hệ TV1 ↔ TV2 cho IT04 và IT06.
/// </summary>
public sealed class FaultInjectingKhachHangRepository : IKhachHangRepository
{
    private readonly IKhachHangRepository _inner;

    public bool FailOnUpdateLoyalty { get; set; }
    public string FailureMessage { get; set; } =
        "FAULT_INJECTION: Mô phỏng sự cố CSDL có chủ đích ở bước cập nhật điểm tích lũy khách hàng.";

    public int UpdateLoyaltyCallCount { get; private set; }
    public int InjectedFailureCount { get; private set; }

    public FaultInjectingKhachHangRepository(IKhachHangRepository inner, bool failOnUpdateLoyalty = true)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
        FailOnUpdateLoyalty = failOnUpdateLoyalty;
    }

    public KhachHang? GetById(int khachHangId, IUnitOfWork? uow = null)
        => _inner.GetById(khachHangId, uow);

    public KhachHang? GetByCode(string maKhachHang, IUnitOfWork? uow = null)
        => _inner.GetByCode(maKhachHang, uow);

    public KhachHang? GetByPhone(string soDienThoai, IUnitOfWork? uow = null)
        => _inner.GetByPhone(soDienThoai, uow);

    public IReadOnlyList<KhachHang> Search(
        string? keyword = null,
        CustomerTier? hangThanhVien = null,
        bool? isActive = null,
        IUnitOfWork? uow = null)
        => _inner.Search(keyword, hangThanhVien, isActive, uow);

    public int Insert(KhachHang customer, IUnitOfWork? uow = null)
        => _inner.Insert(customer, uow);

    public void Update(KhachHang customer, IUnitOfWork? uow = null)
        => _inner.Update(customer, uow);

    public void UpdateLoyalty(
        int khachHangId,
        int diemTichLuy,
        CustomerTier hangThanhVien,
        DateTime updatedAt,
        IUnitOfWork? uow = null)
    {
        UpdateLoyaltyCallCount++;

        if (FailOnUpdateLoyalty)
        {
            InjectedFailureCount++;
            throw new DataAccessException(FailureMessage);
        }

        _inner.UpdateLoyalty(khachHangId, diemTichLuy, hangThanhVien, updatedAt, uow);
    }
}
