using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ Thanh toán công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Bảo đảm giao dịch ACID qua IUnitOfWork và phân quyền RBAC tại tầng Service.
/// </summary>
public sealed class SupplierDebtPaymentService
{
    private readonly IPhieuThanhToanCongNoRepo _paymentRepo;
    private readonly INhaCungCapRepo _nhaCungCapRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;

    public SupplierDebtPaymentService(
        IPhieuThanhToanCongNoRepo paymentRepo,
        INhaCungCapRepo nhaCungCapRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(paymentRepo);
        ArgumentNullException.ThrowIfNull(nhaCungCapRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);

        _paymentRepo = paymentRepo;
        _nhaCungCapRepo = nhaCungCapRepo;
        _uow = uow;
        _userContext = userContext;
    }

    public IReadOnlyList<PhieuThanhToanCongNo> GetPayments(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? nhaCungCapId = null,
        DocumentStatus? trangThai = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (fromDate.HasValue && toDate.HasValue && toDate.Value < fromDate.Value)
        {
            throw new ValidationDomainException("Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
        }

        return _paymentRepo.GetAll(fromDate, toDate, nhaCungCapId, trangThai);
    }

    public PhieuThanhToanCongNo? GetById(int paymentId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        if (paymentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu thanh toán công nợ phải lớn hơn 0.");
        }

        return _paymentRepo.GetById(paymentId);
    }

    /// <summary>
    /// Lập và hoàn tất phiếu thanh toán công nợ NCC trong 1 giao dịch ACID (BR13).
    /// </summary>
    public PhieuThanhToanCongNo PaySupplierDebt(
        string maPhieuChi,
        int nhaCungCapId,
        decimal soTienThanhToan,
        PaymentMethod phuongThucThanhToan = PaymentMethod.BankTransfer,
        string? soThamChieu = null,
        string? ghiChu = null,
        DateTime? paymentDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (string.IsNullOrWhiteSpace(maPhieuChi))
        {
            throw new ValidationDomainException("Mã phiếu chi công nợ không được để trống.");
        }

        if (nhaCungCapId <= 0)
        {
            throw new ValidationDomainException("Vui lòng chọn nhà cung cấp cần thanh toán.");
        }

        string normalizedCode = maPhieuChi.Trim();
        if (_paymentRepo.GetByCode(normalizedCode) is not null)
        {
            throw new BusinessRuleException($"Mã phiếu chi '{normalizedCode}' đã tồn tại trong hệ thống.");
        }

        DateTime effectiveDate = paymentDate ?? DateTime.Now;
        var payment = new PhieuThanhToanCongNo(
            maPhieuChi: normalizedCode,
            ngayThanhToan: effectiveDate,
            nhaCungCapId: nhaCungCapId,
            nguoiLapId: actorUserId,
            soTienThanhToan: soTienThanhToan,
            phuongThucThanhToan: phuongThucThanhToan,
            soThamChieu: soThamChieu,
            trangThai: DocumentStatus.Draft,
            ghiChu: ghiChu,
            createdAt: effectiveDate);

        _uow.BeginTransaction();
        try
        {
            NhaCungCap supplier = _nhaCungCapRepo.GetById(nhaCungCapId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{nhaCungCapId}.");

            if (!supplier.IsActive)
            {
                throw new BusinessRuleException($"Nhà cung cấp '{supplier.TenNCC}' đã ngừng hợp tác.");
            }

            payment.Complete(supplier.CongNoHienTai, effectiveDate);
            _paymentRepo.Add(payment, _uow);

            supplier.DecreaseDebt(soTienThanhToan, effectiveDate);
            _nhaCungCapRepo.Update(supplier, _uow);

            _uow.Commit();
            return payment;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Hủy phiếu thanh toán công nợ trong vòng 24 giờ và hoàn lại dư nợ cho NCC (chỉ Admin — BR13).
    /// </summary>
    public PhieuThanhToanCongNo CancelPayment(int paymentId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (paymentId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu chi cần hủy phải lớn hơn 0.");
        }

        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;

        _uow.BeginTransaction();
        try
        {
            PhieuThanhToanCongNo payment = _paymentRepo.GetById(paymentId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu thanh toán công nợ #{paymentId}.");

            bool wasCompleted = payment.TrangThai == DocumentStatus.Completed;
            payment.Cancel(_userContext.Role!.Value, actorUserId, effectiveCancelTime, reason);
            _paymentRepo.Update(payment, _uow);

            if (wasCompleted)
            {
                NhaCungCap supplier = _nhaCungCapRepo.GetById(payment.NhaCungCapId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{payment.NhaCungCapId}.");

                supplier.IncreaseDebt(payment.SoTienThanhToan, effectiveCancelTime);
                _nhaCungCapRepo.Update(supplier, _uow);
            }

            _uow.Commit();
            return payment;
        }
        catch
        {
            _uow.Rollback();
            throw;
        }
    }
}
