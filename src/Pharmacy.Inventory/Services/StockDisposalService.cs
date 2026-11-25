using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Inventory.Services;

/// <summary>
/// Dịch vụ Kiểm kê &amp; Xuất hủy lô thuốc hết hạn/hỏng (UC03, BR04 — chỉ Admin được duyệt).
/// </summary>
public sealed class StockDisposalService
{
    private readonly IPhieuXuatHuyRepo _disposalRepo;
    private readonly ILoThuocRepo _loThuocRepo;
    private readonly IThuocRepo _thuocRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserContext _userContext;
    private readonly IPharmacyEventBus _eventBus;

    public StockDisposalService(
        IPhieuXuatHuyRepo disposalRepo,
        ILoThuocRepo loThuocRepo,
        IThuocRepo thuocRepo,
        IUnitOfWork uow,
        ICurrentUserContext userContext,
        IPharmacyEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(disposalRepo);
        ArgumentNullException.ThrowIfNull(loThuocRepo);
        ArgumentNullException.ThrowIfNull(thuocRepo);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(userContext);
        ArgumentNullException.ThrowIfNull(eventBus);

        _disposalRepo = disposalRepo;
        _loThuocRepo = loThuocRepo;
        _thuocRepo = thuocRepo;
        _uow = uow;
        _userContext = userContext;
        _eventBus = eventBus;
    }

    public IReadOnlyList<PhieuXuatHuy> GetDisposals(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        DocumentStatus? trangThai = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _disposalRepo.GetAll(fromDate, toDate, trangThai);
    }

    public PhieuXuatHuy? GetDisposalById(int phieuXuatHuyId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _disposalRepo.GetById(phieuXuatHuyId);
    }

    public int CreateDraft(PhieuXuatHuy phieuXuatHuy)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

        if (phieuXuatHuy.TrangThai != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                phieuXuatHuy.TrangThai.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được tạo phiếu xuất hủy mới ở trạng thái Draft.");
        }

        phieuXuatHuy.ValidateBusinessInvariants();
        ValidateDraftLines(phieuXuatHuy);

        return _disposalRepo.Add(phieuXuatHuy);
    }

    public void UpdateDraft(PhieuXuatHuy phieuXuatHuy)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        ArgumentNullException.ThrowIfNull(phieuXuatHuy);

        if (phieuXuatHuy.Id <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy cần cập nhật phải lớn hơn 0.");
        }

        if (phieuXuatHuy.TrangThai != DocumentStatus.Draft)
        {
            throw new InvalidStateTransitionException(
                phieuXuatHuy.TrangThai.ToString(),
                DocumentStatus.Draft.ToString(),
                "Chỉ được chỉnh sửa phiếu xuất hủy ở trạng thái Draft.");
        }

        phieuXuatHuy.ValidateBusinessInvariants();
        ValidateDraftLines(phieuXuatHuy);
        _disposalRepo.Update(phieuXuatHuy);
    }

    public IReadOnlyList<StockBatchReportRow> GetDisposableBatches()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        return _loThuocRepo.GetStockReportRows()
            .Where(r => r.TrangThai != BatchStatus.Disposed && r.SoLuongTon > 0)
            .OrderBy(r => r.HanSuDung)
            .ThenBy(r => r.MaThuoc)
            .ToList()
            .AsReadOnly();
    }

    private void ValidateDraftLines(PhieuXuatHuy phieuXuatHuy)
    {
        foreach (var line in phieuXuatHuy.ChiTiet)
        {
            LoThuoc batch = _loThuocRepo.GetById(line.LoThuocId)
                ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{line.LoThuocId}.");

            if (batch.TrangThai == BatchStatus.Disposed || batch.SoLuongTon < line.SoLuongHuy)
            {
                throw new BusinessRuleException(
                    $"Lô thuốc '{batch.SoLo}' không đủ tồn kho ({batch.SoLuongTon}) hoặc đã xuất hủy.");
            }
        }
    }

    public void CancelDraft(int phieuXuatHuyId, string? reason = null, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        PhieuXuatHuy doc = _disposalRepo.GetById(phieuXuatHuyId)
            ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{phieuXuatHuyId}.");

        doc.Cancel(reason, now);
        _disposalRepo.Update(doc);
    }

    /// <summary>
    /// Duyệt phiếu xuất hủy (BR04): chỉ vai trò Admin được phép thực thi.
    /// </summary>
    public void ApproveDisposal(int phieuXuatHuyId, DateTime? now = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (phieuXuatHuyId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu xuất hủy cần duyệt phải lớn hơn 0.");
        }

        int adminId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        DateTime effectiveNow = now ?? DateTime.Now;
        var touchedDrugIds = new HashSet<int>();
        string maPhieu;

        _uow.BeginTransaction();
        try
        {
            PhieuXuatHuy doc = _disposalRepo.GetById(phieuXuatHuyId, _uow)
                ?? throw new ValidationDomainException($"Không tìm thấy phiếu xuất hủy #{phieuXuatHuyId}.");

            maPhieu = doc.MaPhieuXuatHuy;
            doc.Approve(adminId, effectiveNow);

            foreach (var line in doc.ChiTiet)
            {
                LoThuoc batch = _loThuocRepo.GetById(line.LoThuocId, _uow)
                    ?? throw new ValidationDomainException($"Không tìm thấy lô thuốc #{line.LoThuocId}.");

                batch.DisposeStock(line.SoLuongHuy, effectiveNow);
                _loThuocRepo.Update(batch, _uow);
                touchedDrugIds.Add(batch.ThuocId);
            }

            _disposalRepo.Update(doc, _uow);
            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        foreach (int thuocId in touchedDrugIds)
        {
            Thuoc? drug = _thuocRepo.GetById(thuocId);
            if (drug is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> sellable = _loThuocRepo.GetSellableBatchesByDrugId(thuocId, effectiveNow);
            int remainingStock = sellable.Sum(b => b.SoLuongTon);
            DateTime? nearestExpiry = sellable.Select(b => (DateTime?)b.HanSuDung).Min();

            _eventBus.Publish(new StockChangedEvent(
                ThuocId: drug.Id,
                TenThuoc: drug.TenThuoc,
                SoLuongTonHienTai: remainingStock,
                DinhMucTonToiThieu: drug.DinhMucTonToiThieu,
                Reason: $"Duyệt xuất hủy {maPhieu}",
                OccurredAt: effectiveNow,
                NearestExpiryDate: nearestExpiry));
        }
    }
}
