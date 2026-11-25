using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ Nhập kho thuốc (UC02) cài đặt BR01, BR02, RBAC &amp; giao dịch ACID đa bảng.
/// </summary>
public sealed class ProcurementService
{
    private readonly IPhieuNhapRepo _phieuNhapRepo;
    private readonly ILoThuocRepo _loThuocRepo;
    private readonly INhaCungCapRepo _nhaCungCapRepo;
    private readonly IThuocRepo _thuocRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;

    public ProcurementService(
        IPhieuNhapRepo phieuNhapRepo,
        ILoThuocRepo loThuocRepo,
        INhaCungCapRepo nhaCungCapRepo,
        IThuocRepo thuocRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(phieuNhapRepo);
        ArgumentNullException.ThrowIfNull(loThuocRepo);
        ArgumentNullException.ThrowIfNull(nhaCungCapRepo);
        ArgumentNullException.ThrowIfNull(thuocRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);
        ArgumentNullException.ThrowIfNull(eventBus);

        _phieuNhapRepo = phieuNhapRepo;
        _loThuocRepo = loThuocRepo;
        _nhaCungCapRepo = nhaCungCapRepo;
        _thuocRepo = thuocRepo;
        _uow = uow;
        _userContext = userContext;
        _eventBus = eventBus;
    }

    public IReadOnlyList<PhieuNhap> GetImports(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? nhaCungCapId = null,
        DocumentStatus? trangThai = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _phieuNhapRepo.GetAll(fromDate, toDate, nhaCungCapId, trangThai);
    }

    public PhieuNhap? GetImportById(int phieuNhapId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _phieuNhapRepo.GetById(phieuNhapId);
    }

    public int CreateDraft(PhieuNhap phieuNhap)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(phieuNhap);

        if (phieuNhap.TrangThai != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                phieuNhap.TrangThai.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được tạo mới phiếu nhập ở trạng thái Draft.");
        }

        phieuNhap.ValidateBusinessInvariants();
        ValidateActiveSupplierAndDrugs(phieuNhap);
        return _phieuNhapRepo.Add(phieuNhap);
    }

    public void UpdateDraft(PhieuNhap phieuNhap)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(phieuNhap);

        if (phieuNhap.Id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập cần cập nhật phải lớn hơn 0.");
        }

        if (phieuNhap.TrangThai != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                phieuNhap.TrangThai.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được chỉnh sửa phiếu nhập ở trạng thái Draft.");
        }

        phieuNhap.ValidateBusinessInvariants();
        ValidateActiveSupplierAndDrugs(phieuNhap);
        _phieuNhapRepo.Update(phieuNhap);
    }

    public IReadOnlyList<LoThuoc> ApproveImport(int phieuNhapId, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (phieuNhapId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập cần duyệt phải lớn hơn 0.");
        }

        DateTime effectiveNow = now ?? DateTime.Now;
        IReadOnlyList<LoThuoc> createdBatches;
        PhieuNhap importDoc;

        _uow.BeginTransaction();
        try
        {
            importDoc = _phieuNhapRepo.GetById(phieuNhapId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu nhập #{phieuNhapId}.");

            NhaCungCap supplier = _nhaCungCapRepo.GetById(importDoc.NhaCungCapId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{importDoc.NhaCungCapId}.");

            if (!supplier.IsActive)
            {
                throw new BusinessRuleException($"Nhà cung cấp '{supplier.TenNCC}' đã ngừng hợp tác.");
            }

            createdBatches = importDoc.Approve(effectiveNow);
            _phieuNhapRepo.Update(importDoc, _uow);

            foreach (var batch in createdBatches)
            {
                _loThuocRepo.Add(batch, _uow);
            }

            supplier.IncreaseDebt(importDoc.CalculateTotalAmount(), effectiveNow);
            _nhaCungCapRepo.Update(supplier, _uow);

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        PublishStockEvents(createdBatches.Select(b => b.ThuocId), $"Duyệt phiếu nhập {importDoc.MaPhieuNhap}", effectiveNow);
        return createdBatches;
    }

    public void CancelImport(int phieuNhapId, string? reason = null, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        if (phieuNhapId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu nhập cần hủy phải lớn hơn 0.");
        }

        DateTime effectiveNow = now ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        string maPhieu;
        bool wasCompleted;

        _uow.BeginTransaction();
        try
        {
            PhieuNhap importDoc = _phieuNhapRepo.GetById(phieuNhapId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu nhập #{phieuNhapId}.");

            maPhieu = importDoc.MaPhieuNhap;
            wasCompleted = importDoc.TrangThai == DocumentStatus.Completed;

            if (wasCompleted)
            {
                IReadOnlyList<LoThuoc> batches = _loThuocRepo.GetByPhieuNhapId(phieuNhapId, _uow);
                bool hasUsedBatches = batches.Any(b => !b.CanCancelImport());
                importDoc.Cancel(hasUsedBatches, reason, effectiveNow);

                foreach (var batch in batches)
                {
                    batch.MarkCancelledByImport(effectiveNow);
                    _loThuocRepo.Update(batch, _uow);
                    touchedDrugIds.Add(batch.ThuocId);
                }

                NhaCungCap supplier = _nhaCungCapRepo.GetById(importDoc.NhaCungCapId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{importDoc.NhaCungCapId}.");

                supplier.DecreaseDebt(importDoc.CalculateTotalAmount(), effectiveNow);
                _nhaCungCapRepo.Update(supplier, _uow);
            }
            else
            {
                importDoc.Cancel(false, reason, effectiveNow);
            }

            _phieuNhapRepo.Update(importDoc, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        if (wasCompleted && touchedDrugIds.Count > 0)
        {
            PublishStockEvents(touchedDrugIds, $"Hủy phiếu nhập {maPhieu}", effectiveNow);
        }
    }

    private void ValidateActiveSupplierAndDrugs(PhieuNhap phieuNhap)
    {
        NhaCungCap supplier = _nhaCungCapRepo.GetById(phieuNhap.NhaCungCapId)
            ?? throw new ValidationDomainException($"Không tìm thấy nhà cung cấp #{phieuNhap.NhaCungCapId}.");

        if (!supplier.IsActive)
        {
            throw new BusinessRuleException($"Nhà cung cấp '{supplier.TenNCC}' đã ngừng hợp tác.");
        }

        foreach (var line in phieuNhap.ChiTiet)
        {
            Thuoc drug = _thuocRepo.GetById(line.ThuocId)
                ?? throw new ValidationDomainException($"Không tìm thấy thuốc #{line.ThuocId}.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.TenThuoc}' đã ngừng kinh doanh, không thể nhập kho.");
            }
        }
    }

    private void PublishStockEvents(IEnumerable<int> thuocIds, string reason, DateTime occurredAt)
    {
        foreach (int thuocId in thuocIds.Distinct())
        {
            Thuoc? drug = _thuocRepo.GetById(thuocId);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> batches = _loThuocRepo.GetSellableBatchesByDrugId(thuocId, occurredAt);
            int totalStock = batches.Sum(b => b.SoLuongTon);
            DateTime? nearestExpiry = batches.Select(b => (DateTime?)b.HanSuDung).Min();

            _eventBus.Publish(new StockChangedEvent(
                ThuocId: drug.Id,
                TenThuoc: drug.TenThuoc,
                SoLuongTonHienTai: totalStock,
                DinhMucTonToiThieu: drug.DinhMucTonToiThieu,
                Reason: reason,
                OccurredAt: occurredAt,
                NearestExpiryDate: nearestExpiry));
        }
    }
}
