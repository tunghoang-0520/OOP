# Sơ đồ Lớp UML Tổng thể (UML Class Diagram — 50 Lớp & Interface Thực chất)

> Đồng bộ **1–1 tuyệt đối** với mã nguồn C# và Composition Root [`CauHinhPhuThuoc.cs`](../../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs).  
> Đáp ứng tiêu chí **`4.1`**, **`4.4`**, **`4.5`**, **`4.6`** của [Checklist_BTL_HTTTQL_v2026.md](../Checklist_BTL_HTTTQL_v2026.md).

## 1. Thống kê tổng quan & Quy tắc đếm lớp thực chất

| Phân hệ / Tầng | Số lớp / interface | Phạm vi thực chất |
| :--- | :---: | :--- |
| **`NhaThuoc.DungChung`** (`[Shared]`) | **14** | 3 abstract base classes (`ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo`), 3 Domain Entities dùng chung (`Thuoc`, `QuyDoiDonViThuoc`, `NguoiDung`), 8 Interfaces hợp đồng/bảo mật |
| **`NhaThuoc.KhoThuoc`** (`[TV2]`) | **16** | 7 Domain Entities, 5 Services (`BoPhanBoFefo`, `DichVuKho`, `DichVuNhapHang`, `DichVuXuatHuyKho`, `DichVuThanhToanCongNo`), 1 Engine đa hình (`BoKiemToanChungTu`), 3 lớp Pattern (`NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver`) |
| **`NhaThuoc.BanHang`** (`[TV1]`) | **16** | 6 Domain Entities, 1 Interface + 4 Strategy classes, 1 Resolver, 2 lớp Observer/EventBus, 1 Facade (`ThanhToanFacade`), 1 Service (`DichVuDoiTra`) |
| **`NhaThuoc.HaTang`** (`[Infrastructure]`) | **4** | `DonViCongViecSql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` (chứng minh DIP & Realization) |
| **Tổng cộng** | **50** | **100% lớp/interface có hành vi/bất biến/hợp đồng thực chất** (KHÔNG tính DTO rỗng, Enum ≤ 2 giá trị, `Program.cs` hay tệp sinh tự động) |

---

## 2. Sơ đồ Lớp UML Tổng (`classDiagram` — Mermaid)

```mermaid
classDiagram
    direction TB

    namespace NhaThuoc_DungChung {
        class ThucTheCoSo {
            <<abstract>>
            +int Id
            +DateTime CreatedAt
            +DateTime? UpdatedAt
            #ThucTheCoSo(int id, DateTime? createdAt, DateTime? updatedAt)
            +SetId(int id) void
            +MarkUpdated(DateTime? now) void
            +Equals(object? obj) bool
            +GetHashCode() int
        }

        class ChungTuCoSo {
            <<abstract>>
            +string DocumentCode
            +DateTime DocumentDate
            +int CreatedByUserId
            +TrangThaiChungTu Status
            +string? Notes
            +string DocumentTypeCode*
            #EnsureStatus(TrangThaiChungTu expected, string actionName) void
            +UpdateNote(string? notes, DateTime? now) void
            +CalculateTotalAmount()* decimal
            +ValidateBusinessInvariants()* void
            +GetLedgerSummary()* TomTatSoCaiChungTu
        }

        class DoiTuongNguoiCoSo {
            <<abstract>>
            +string Code
            +string FullName
            +string? PhoneNumber
            +string? Email
            +string? Address
            +bool IsActive
            +UpdateContactInfo(string fullName, string? phoneNumber, string? email, string? address, DateTime? now) void
            +Deactivate(DateTime? now) void
            +Activate(DateTime? now) void
            +GetDisplayProfile()* string
            +GetContactSummary() string
        }

        class Thuoc {
            +string DrugCode
            +string? Barcode
            +string DrugName
            +string ActiveIngredient
            +string Unit
            +decimal ListPrice
            +int MinimumStockLevel
            +int? MaximumStockLevel
            +string StorageCondition
            +bool IsPrescriptionDrug
            +bool IsReturnable
            +bool IsActive
            +UpdateDetails(string drugName, string activeIngredient, string unit, DateTime? now) void
            +ChangeListedPrice(decimal newPrice, DateTime? now) void
            +UpdateMinimumStockThreshold(int newThreshold, DateTime? now) void
            +UpdateMaximumStockThreshold(int? newMaxThreshold, DateTime? now) void
            +Deactivate(DateTime? now) void
            +Activate(DateTime? now) void
        }

        class QuyDoiDonViThuoc {
            +int DrugId
            +string UnitName
            +int ConversionFactor
            +decimal SellingPrice
            +bool IsBaseUnit
            +int SortOrder
        }

        class NguoiDung {
            +string UserCode
            +string Username
            +string PasswordHash
            +VaiTroNguoiDung Role
            +string? Degree
            +string? DegreeNumber
            +string? DegreeIssuedBy
            +DateTime? DegreeIssuedDate
            +string? DegreeImageUrl
            +CreateWithPlainPassword(string userCode, string username, string plainPassword, string fullName, VaiTroNguoiDung role, IBoBamMatKhau passwordHasher)$ NguoiDung
            +UpdateDegree(string? degree, string? degreeNumber, string? degreeIssuedBy, DateTime? degreeIssuedDate, string? degreeImageUrl, DateTime? now) void
            +XacThucMatKhau(string plainPassword, IBoBamMatKhau passwordHasher) bool
            +EnsureAccountActive() void
            +ChangePassword(string currentPlainPassword, string newPlainPassword, IBoBamMatKhau passwordHasher, DateTime? now) void
            +ResetPassword(string newPlainPassword, IBoBamMatKhau passwordHasher, DateTime? now) void
            +LockAccount(DateTime? now) void
            +UnlockAccount(DateTime? now) void
            +ChangeRole(VaiTroNguoiDung newRole, DateTime? now) void
            +HasRole(VaiTroNguoiDung role) bool
            +HasAnyRole(VaiTroNguoiDung[] roles) bool
            +GetDisplayProfile() string
            +GetContactSummary() string
        }

        class IDonViCongViec {
            <<interface>>
            +bool HasActiveTransaction
            +BatDauGiaoDich() void
            +XacNhanGiaoDich() void
            +HoanTacGiaoDich() void
        }

        class IDichVuKho {
            <<interface>>
            +PhanBoVaTruKhoFefo(int drugId, int quantity, DateTime saleDate, IDonViCongViec uow) IReadOnlyList~KetQuaPhanBoLo~
            +HoanTonLoThuoc(IReadOnlyList~YeuCauHoanTonLo~ items, IDonViCongViec uow) void
            +DeductSpecificBatchStock(IReadOnlyList~YeuCauTruTonLo~ items, DateTime referenceDate, IDonViCongViec uow) void
            +RecordDefectiveReturnForDisposal(string returnDocumentCode, IReadOnlyList~YeuCauHoanTonLo~ defectiveItems, int actorUserId, DateTime returnDate, IDonViCongViec uow) void
        }

        class IDichVuTruyVanKho {
            <<interface>>
            +GetDrugInfo(int drugId) ThongTinTomTatThuocDto?
            +SearchAvailableDrugs(string? keyword) IReadOnlyList~ThongTinTomTatThuocDto~
            +GetDrugUnitConversions(int drugId) IReadOnlyList~ThongTinQuyDoiDonViDto~
        }

        class ITrucSuKienNhaThuoc {
            <<interface>>
            +Subscribe~TEvent~(IBoQuanSatSuKien~TEvent~ observer) void
            +Unsubscribe~TEvent~(IBoQuanSatSuKien~TEvent~ observer) void
            +Publish~TEvent~(TEvent domainEvent) void
        }

        class IBoQuanSatSuKien {
            <<interface>>
            +Handle(TEvent domainEvent) void
        }

        class IBoXuatBaoCao {
            <<interface>>
            +string FormatCode
            +string DisplayName
            +string FileExtension
            +XuatBaoCao(YeuCauXuatBaoCao request, string outputFilePath) void
        }

        class IBoBamMatKhau {
            <<interface>>
            +BamMatKhau(string plainPassword) string
            +XacThucMatKhau(string plainPassword, string storedHash) bool
        }

        class INguoiDungHienTai {
            <<interface>>
            +int? UserId
            +string? Username
            +string? FullName
            +VaiTroNguoiDung? Role
            +bool IsAuthenticated
            +SetCurrentUser(int userId, string username, string fullName, VaiTroNguoiDung role) void
            +Clear() void
        }
    }

    namespace NhaThuoc_KhoThuoc_TV2 {
        class NhaCungCap {
            +string SupplierCode
            +string SupplierName
            +string? TaxCode
            +string? ContactPerson
            +int PaymentTermDays
            +decimal CurrentDebt
            +UpdateProfile(string supplierName, string? taxCode, string? phoneNumber, string? email, string? address, string? contactPerson, int paymentTermDays) void
            +IncreaseDebt(decimal amount, DateTime? now) void
            +DecreaseDebt(decimal amount, DateTime? now) void
            +GetDisplayProfile() string
            +GetContactSummary() string
        }

        class LoThuoc {
            +int DrugId
            +int ImportReceiptId
            +string BatchNumber
            +DateTime ManufactureDate
            +DateTime ExpiryDate
            +int InitialQuantity
            +int QuantityOnHand
            +decimal HistoricalCostPrice
            +TrangThaiLoThuoc Status
            +IsExpiredAt(DateTime referenceDate) bool
            +IsNearExpiryAt(DateTime referenceDate, int warningDays) bool
            +IsSellableAt(DateTime saleDate) bool
            +CanCancelImport() bool
            +CalculateRemainingStockValue() decimal
            +TruTonKho(int quantity, DateTime saleDate, DateTime? now) void
            +HoanTonKho(int quantity, DateTime? now) void
            +ReverseRestoredStock(int quantity, DateTime? now) void
            +MarkExpired(DateTime referenceDate, DateTime? now) void
            +DisposeStock(int disposeQuantity, DateTime? now) void
            +AdjustStockQuantity(int actualQuantity, DateTime? now) void
        }

        class PhieuNhap {
            -List~ChiTietPhieuNhap~ _items
            +int SupplierId
            +decimal DiscountAmount
            +decimal VatPercent
            +decimal VatAmount
            +decimal PaidAmount
            +decimal TotalImportAmount
            +decimal DebtIncreaseAmount
            +string ImportReceiptCode
            +IReadOnlyList~ChiTietPhieuNhap~ Items
            +string DocumentTypeCode
            +SetFinancialTerms(decimal discountAmount, decimal vatPercent, decimal paidAmount, DateTime? now) void
            +ChangeSupplier(int supplierId, DateTime? now) void
            +AddLineItem(int drugId, string batchNumber, DateTime manufactureDate, DateTime expiryDate, int quantity, decimal unitImportPrice, DateTime? now) ChiTietPhieuNhap
            +UpdateLineItem(int drugId, string oldBatchNumber, string newBatchNumber, DateTime manufactureDate, DateTime expiryDate, int quantity, decimal unitImportPrice, DateTime? now) void
            +RemoveLineItem(int drugId, string batchNumber, DateTime? now) void
            +Approve(DateTime? now) IReadOnlyList~LoThuoc~
            +Cancel(bool hasUsedBatches, string? reason, DateTime? now) void
            +CalculateSubtotal() decimal
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() TomTatSoCaiChungTu
        }

        class ChiTietPhieuNhap {
            +int ImportReceiptId
            +int DrugId
            +string BatchNumber
            +DateTime ManufactureDate
            +DateTime ExpiryDate
            +int Quantity
            +decimal UnitImportPrice
            +decimal LineTotal
            +ValidateShelfLifeForImport(DateTime importDate) void
            +UpdateLine(string batchNumber, DateTime manufactureDate, DateTime expiryDate, int quantity, decimal unitImportPrice, DateTime? now) void
        }

        class PhieuXuatHuy {
            -List~ChiTietPhieuXuatHuy~ _items
            +string DisposalReceiptCode
            +bool IsFromDefectiveReturn
            +string DisposalReason
            +LoaiXuatHuy LoaiXuatHuy
            +int? ApprovedByUserId
            +DateTime? ApprovedAt
            +IReadOnlyList~ChiTietPhieuXuatHuy~ Items
            +string DocumentTypeCode
            +UpdateReason(string disposalReason, DateTime? now) void
            +UpdateDisposalType(LoaiXuatHuy disposalType, DateTime? now) void
            +AddLineItem(int batchId, int disposedQuantity, decimal historicalCostPrice, DateTime? now) ChiTietPhieuXuatHuy
            +UpdateLineItem(int batchId, int disposedQuantity, DateTime? now) void
            +RemoveLineItem(int batchId, DateTime? now) void
            +Approve(int approvedByUserId, DateTime? now) void
            +Cancel(string? reason, DateTime? now) void
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() TomTatSoCaiChungTu
        }

        class ChiTietPhieuXuatHuy {
            +int DisposalReceiptId
            +int BatchId
            +int DisposedQuantity
            +decimal HistoricalCostPrice
            +decimal LossAmount
            +UpdateQuantity(int disposedQuantity, DateTime? now) void
        }

        class PhieuThanhToanCongNo {
            +string PaymentCode
            +DateTime PaymentDate
            +int SupplierId
            +decimal PaymentAmount
            +PhuongThucThanhToan PhuongThucThanhToan
            +string? ReferenceNumber
            +string? CancelReason
            +int? CancelledByUserId
            +DateTime? CancelledAt
            +string DocumentTypeCode
            +Complete(decimal currentSupplierDebt, DateTime? now) void
            +Cancel(VaiTroNguoiDung actorRole, int actorUserId, DateTime cancelTime, string reason, int? maxCancelWindowHours) void
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() TomTatSoCaiChungTu
        }

        class BoPhanBoFefo {
            +Allocate(int drugId, int requestedQuantity, DateTime saleDate, IEnumerable~LoThuoc~ candidateBatches, DateTime? now, string stockOutStrategy, int nearExpiryLockDays) IReadOnlyList~KetQuaPhanBoLo~
        }

        class DichVuKho {
            -IKhoThuoc _drugRepo
            -IKhoLoThuoc _batchRepo
            -BoPhanBoFefo _fefoAllocator
            -ITrucSuKienNhaThuoc _eventBus
            -IKhoPhieuXuatHuy? _disposalRepo
            -ICungCapCauHinhHeThong? _systemConfigProvider
            -IKhoQuyDoiDonViThuoc? _unitConversionRepo
            +PhanBoVaTruKhoFefo(int drugId, int quantity, DateTime saleDate, IDonViCongViec uow) IReadOnlyList~KetQuaPhanBoLo~
            +HoanTonLoThuoc(IReadOnlyList~YeuCauHoanTonLo~ items, IDonViCongViec uow) void
            +DeductSpecificBatchStock(IReadOnlyList~YeuCauTruTonLo~ items, DateTime referenceDate, IDonViCongViec uow) void
            +RecordDefectiveReturnForDisposal(string returnDocumentCode, IReadOnlyList~YeuCauHoanTonLo~ defectiveItems, int actorUserId, DateTime returnDate, IDonViCongViec uow) void
            +GetDrugInfo(int drugId) ThongTinTomTatThuocDto?
            +SearchAvailableDrugs(string? keyword) IReadOnlyList~ThongTinTomTatThuocDto~
            +GetDrugUnitConversions(int drugId) IReadOnlyList~ThongTinQuyDoiDonViDto~
        }

        class DichVuNhapHang {
            -IKhoPhieuNhap _importReceiptRepo
            -IKhoLoThuoc _batchRepo
            -IKhoNhaCungCap _supplierRepo
            -IKhoThuoc _drugRepo
            -IDonViCongViec _uow
            -INguoiDungHienTai _userContext
            -ITrucSuKienNhaThuoc _eventBus
            +GetImports(DateTime? fromDate, DateTime? toDate, TrangThaiChungTu? status) IReadOnlyList~PhieuNhap~
            +GetImportById(int importReceiptId) PhieuNhap?
            +CreateDraft(PhieuNhap importReceipt) int
            +UpdateDraft(PhieuNhap importReceipt) void
            +DuyetPhieuNhap(int importReceiptId, DateTime? now) IReadOnlyList~LoThuoc~
            +CancelImport(int importReceiptId, string? reason, DateTime? now) void
        }

        class DichVuXuatHuyKho {
            -IKhoPhieuXuatHuy _disposalReceiptRepo
            -IKhoLoThuoc _batchRepo
            -IKhoThuoc _drugRepo
            -IDonViCongViec _uow
            -INguoiDungHienTai _userContext
            -ITrucSuKienNhaThuoc _eventBus
            +GetDisposals(DateTime? fromDate, DateTime? toDate, TrangThaiChungTu? status) IReadOnlyList~PhieuXuatHuy~
            +GetDisposalById(int disposalReceiptId) PhieuXuatHuy?
            +CreateDraft(PhieuXuatHuy disposalReceipt) int
            +UpdateDraft(PhieuXuatHuy disposalReceipt) void
            +CancelDraft(int disposalReceiptId, string? reason, DateTime? now) void
            +ApproveDisposal(int disposalReceiptId, DateTime? now) void
        }

        class DichVuThanhToanCongNo {
            -IKhoPhieuThanhToanCongNo _debtPaymentRepo
            -IKhoNhaCungCap _supplierRepo
            -IDonViCongViec _uow
            -INguoiDungHienTai _userContext
            -ICungCapCauHinhHeThong? _systemConfigProvider
            +GetPayments(DateTime? fromDate, DateTime? toDate, int? supplierId) IReadOnlyList~PhieuThanhToanCongNo~
            +GetById(int paymentId) PhieuThanhToanCongNo?
            +ThanhToanCongNoNcc(string paymentCode, int supplierId, decimal paymentAmount, PhuongThucThanhToan paymentMethod, string? referenceNumber, string? notes, DateTime? paymentDate) PhieuThanhToanCongNo
            +CancelPayment(int paymentId, string reason, DateTime? cancelTime) PhieuThanhToanCongNo
        }

        class BoKiemToanChungTu {
            +GenerateAuditSummary(IEnumerable~ChungTuCoSo~ documents) DocumentAuditReport
        }

        class NhaMayXuatBaoCaoFactory {
            -Dictionary _registry
            +Register(IBoXuatBaoCao exporter) void
            +Create(string formatCode) IBoXuatBaoCao
            +Supports(string formatCode) bool
            +GetSupportedFormats() IReadOnlyList~ReportFormatOption~
        }

        class QuanSatTonThapObserver {
            -ITrucSuKienNhaThuoc _eventBus
            -Dictionary _activeAlerts
            -bool _subscribed
            +Attach() void
            +Detach() void
            +GetCurrentAlerts() IReadOnlyList~InventoryAlertItem~
            +Handle(SuKienTonKhoThayDoi domainEvent) void
            +Dispose() void
        }

        class QuanSatCanHanObserver {
            -ITrucSuKienNhaThuoc _eventBus
            -int _warningDays
            -Dictionary _activeAlerts
            -bool _subscribed
            +DateTime? LastInvoiceCompletedAt
            +string? LastInvoiceCode
            +Attach() void
            +Detach() void
            +GetCurrentAlerts() IReadOnlyList~MucCanhBaoKho~
            +Handle(SuKienTonKhoThayDoi domainEvent) void
            +Handle(SuKienHoaDonHoanTat domainEvent) void
            +Dispose() void
        }
    }

    namespace NhaThuoc_BanHang_TV1 {
        class KhachHang {
            +string CustomerCode
            +DateTime? DateOfBirth
            +byte? Gender
            +string? CitizenId
            +string? HealthInsuranceNumber
            +string? AllergyNotes
            +int LoyaltyPoints
            +HangKhachHang MemberTier
            +CalculateTier(int points)$ HangKhachHang
            +CalculatePointsFromAmount(decimal paidAmount, decimal? amountPerPoint)$ int
            +EarnPoints(decimal paidAmount, DateTime? now, decimal? amountPerPoint) int
            +DeductPoints(int points, DateTime? now) int
            +RestorePoints(int points, DateTime? now) int
            +GetDisplayProfile() string
            +GetContactSummary() string
        }

        class HoaDon {
            -List~ChiTietHoaDon~ _items
            +string InvoiceCode
            +int? CustomerId
            +PhuongThucThanhToan PhuongThucThanhToan
            +string DiscountStrategyCode
            +decimal Subtotal
            +decimal DiscountAmount
            +decimal TotalAmount
            +int EarnedPoints
            +string? CancelReason
            +int? CancelledByUserId
            +DateTime? CancelledAt
            +IReadOnlyList~ChiTietHoaDon~ Items
            +string DocumentTypeCode
            +AddLineItem(int drugId, int batchId, int quantity, decimal historicalUnitPrice, decimal historicalCostPrice, DateTime? now) ChiTietHoaDon
            +RemoveLineItem(int batchId, DateTime? now) void
            +LoadExistingLineItem(ChiTietHoaDon item) void
            +AssignCustomer(int? customerId, DateTime? now) void
            +ChangePaymentMethod(PhuongThucThanhToan paymentMethod, DateTime? now) void
            +ApplyDiscountAmount(decimal discountAmount, string strategyCode, DateTime? now) void
            +ApplyDiscount(IChienLuocGiamGiaStrategy strategy, KhachHang? customer, DateTime? now) decimal
            +Complete(int awardedPoints, DateTime? now) void
            +Cancel(VaiTroNguoiDung actorRole, int actorUserId, DateTime cancelTime, string reason, int? maxCancelWindowHours) void
            +CalculateTotalCostOfGoods() decimal
            +CalculateGrossProfit() decimal
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() TomTatSoCaiChungTu
        }

        class ChiTietHoaDon {
            +int InvoiceId
            +int DrugId
            +int BatchId
            +int Quantity
            +decimal HistoricalUnitPrice
            +decimal HistoricalCostPrice
            +decimal LineTotal
            +decimal TotalCost
            +CalculateGrossProfit() decimal
            +AttachToInvoice(int invoiceId) void
        }

        class PhieuDoiTra {
            -List~ChiTietPhieuDoiTra~ _items
            +string ReturnDocumentCode
            +int OriginalInvoiceId
            +int? CustomerId
            +string Reason
            +decimal TotalRefundAmount
            +IReadOnlyList~ChiTietPhieuDoiTra~ Items
            +string DocumentTypeCode
            +AddLineItem(int drugId, int batchId, int returnedQuantity, decimal historicalRefundUnitPrice, bool restockToInventory, DateTime? now) ChiTietPhieuDoiTra
            +LoadExistingLineItem(ChiTietPhieuDoiTra item) void
            +EnsureWithinReturnWindow(DateTime originalInvoiceDate, int? maxReturnWindowDays) void
            +Complete(DateTime? now) void
            +Cancel(VaiTroNguoiDung actorRole, DateTime cancelTime, string reason, int? maxCancelWindowHours) void
            +CalculateTotalAmount() decimal
            +ValidateBusinessInvariants() void
            +GetLedgerSummary() TomTatSoCaiChungTu
        }

        class ChiTietPhieuDoiTra {
            +int ReturnDocumentId
            +int DrugId
            +int BatchId
            +int ReturnedQuantity
            +decimal HistoricalRefundUnitPrice
            +bool RestockToInventory
            +decimal RefundLineTotal
            +AttachToReturn(int returnDocumentId) void
        }

        class KhuyenMai {
            +string PromotionCode
            +string ProgramName
            +LoaiGiamGiaKhuyenMai DiscountType
            +decimal DiscountValue
            +decimal? MaxDiscountAmount
            +decimal MinOrderAmount
            +PhamViApDungKhuyenMai ApplicableScope
            +int? TargetDrugId
            +HangKhachHang? MinMemberTier
            +int? UsageLimit
            +int UsedCount
            +DateTime StartDate
            +DateTime EndDate
            +bool IsActive
            +Activate(DateTime? now) void
            +Deactivate(DateTime? now) void
            +HasRemainingUsage() bool
            +IsEligibleForCustomer(KhachHang? customer) bool
            +IncrementUsage(DateTime? now) void
            +DecrementUsage(DateTime? now) void
            +IsEffectiveOn(DateTime saleDate) bool
            +IsEligibleAt(DateTime saleDate, decimal subtotal) bool
            +CalculateDiscountAmount(DateTime saleDate, decimal subtotal, decimal? minOrderCheckSubtotal) decimal
            +GetDiscountSummary() string
        }

        class IChienLuocGiamGiaStrategy {
            <<interface>>
            +string Code
            +string DisplayName
            +bool RequiresDrugDetails
            +TinhGiamGia(HoaDon invoice, KhachHang? customer) decimal
            +CalculateDiscountForDrugs(HoaDon invoice, KhachHang? customer, IReadOnlyDictionary~int_ThongTinTomTatThuocDto~ drugMap) decimal
        }

        class ChienLuocKhongGiamGiaStrategy {
            +string Code
            +string DisplayName
            +TinhGiamGia(HoaDon invoice, KhachHang? customer) decimal
        }

        class ChienLuocGiamTheoHangThanhVienStrategy {
            +string Code
            +string DisplayName
            +TinhGiamGia(HoaDon invoice, KhachHang? customer) decimal
            -GetRateForTier(HangKhachHang tier)$ decimal
        }

        class ChienLuocGiamTheoDonLonStrategy {
            -ICungCapCauHinhHeThong? _configProvider
            +string Code
            +string DisplayName
            +TinhGiamGia(HoaDon invoice, KhachHang? customer) decimal
        }

        class ChienLuocGiamTheoKhuyenMaiStrategy {
            +KhuyenMai KhuyenMai
            +string Code
            +string DisplayName
            +bool RequiresDrugDetails
            +KhuyenMai? AssociatedPromotion
            +TinhGiamGia(HoaDon invoice, KhachHang? customer) decimal
            +CalculateDiscountForDrugs(HoaDon invoice, KhachHang? customer, IReadOnlyDictionary~int_ThongTinTomTatThuocDto~ drugMap) decimal
            +ExtractPromotionCode(string strategyCode)$ string
        }

        class BoChonChienLuocGiamGia {
            -Dictionary _strategiesByCode
            -IReadOnlyList~IChienLuocGiamGiaStrategy~ _orderedStrategies
            -IKhoKhuyenMai? _promotionRepo
            +GetAllStrategies() IReadOnlyList~IChienLuocGiamGiaStrategy~
            +GetAllStrategiesWithCatalogPromotions(DateTime? asOfDate) IReadOnlyList~IChienLuocGiamGiaStrategy~
            +Resolve(string? code) IChienLuocGiamGiaStrategy
            +TryResolve(string? code, out IChienLuocGiamGiaStrategy? strategy) bool
        }

        class TrucSuKienNhaThuoc {
            -object _syncRoot
            -Dictionary _subscribers
            +Subscribe~TEvent~(IBoQuanSatSuKien~TEvent~ observer) void
            +Unsubscribe~TEvent~(IBoQuanSatSuKien~TEvent~ observer) void
            +Publish~TEvent~(TEvent domainEvent) void
            +GetSubscriberCount~TEvent~() int
        }

        class QuanSatDashboardObserver {
            -ITrucSuKienNhaThuoc _eventBus
            -Queue~string~ _recentActivities
            -bool _subscribed
            +Attach() void
            +Detach() void
            +Handle(SuKienHoaDonHoanTat domainEvent) void
            +Handle(SuKienHoaDonDaHuy domainEvent) void
            +Handle(SuKienDoiTraHoanTat domainEvent) void
            +Handle(SuKienDoiTraDaHuy domainEvent) void
            +GetSnapshot() BanChupChiSoDashboard
            +ResetSessionMetrics() void
            +Dispose() void
        }

        class ThanhToanFacade {
            -IDichVuKho _inventoryService
            -IDichVuTruyVanKho _inventoryQueryService
            -IKhoHoaDon _invoiceRepo
            -IKhoKhachHang _customerRepo
            -BoChonChienLuocGiamGia _discountStrategyResolver
            -IDonViCongViec _uow
            -ITrucSuKienNhaThuoc _eventBus
            -INguoiDungHienTai _userContext
            -IKhoPhieuDoiTra? _returnReceiptRepo
            -ICungCapCauHinhHeThong? _systemConfigProvider
            -IKhoKhuyenMai? _promotionRepo
            +HoanTatBanHang(YeuCauHoanTatBanHang request) KetQuaHoanTatBanHang
            +HuyHoaDon(int invoiceId, string reason, DateTime? cancelTime) HoaDon
            -ExecuteSaleTransaction(...) HoaDon
            -ExecuteCancelTransaction(...) void
        }

        class DichVuDoiTra {
            -IKhoPhieuDoiTra _returnRepo
            -IKhoHoaDon _invoiceRepo
            -IKhoKhachHang _customerRepo
            -IDichVuKho _inventoryService
            -IDichVuTruyVanKho? _inventoryQueryService
            -IDonViCongViec _uow
            -ITrucSuKienNhaThuoc _eventBus
            -INguoiDungHienTai _userContext
            -ICungCapCauHinhHeThong? _systemConfigProvider
            +GetById(int returnDocumentId) PhieuDoiTra?
            +GetReturnableLinesForInvoice(int originalInvoiceId) IReadOnlyList~DongHoaDonCoTheDoiTraDto~
            +TaoVaHoanTatDoiTra(YeuCauTaoPhieuDoiTra request) KetQuaDoiTra
            +CancelReturn(int returnDocumentId, string reason, DateTime? cancelTime) PhieuDoiTra
        }
    }

    namespace NhaThuoc_HaTang {
        class DonViCongViecSql {
            -SqlConnectionFactory _connectionFactory
            -List~Action~ _afterCommitCallbacks
            -SqlConnection? _connection
            -SqlTransaction? _transaction
            +bool HasActiveTransaction
            +BatDauGiaoDich() void
            +RegisterAfterCommit(Action callback) void
            +XacNhanGiaoDich() void
            +HoanTacGiaoDich() void
            +Dispose() void
        }

        class BoXuatExcel {
            -ICungCapCauHinhHeThong? _systemConfigProvider
            +string FormatCode
            +string DisplayName
            +string FileExtension
            +XuatBaoCao(YeuCauXuatBaoCao request, string outputFilePath) void
        }

        class BoXuatPdf {
            +string FormatCode
            +string DisplayName
            +string FileExtension
            +XuatBaoCao(YeuCauXuatBaoCao request, string outputFilePath) void
        }

        class BoBamMatKhauPbkdf2 {
            -int _iterations
            +BamMatKhau(string plainPassword) string
            +XacThucMatKhau(string plainPassword, string storedHash) bool
        }
    }

    %% 1. INHERITANCE (Ke thua)
    ThucTheCoSo <|-- ChungTuCoSo
    ThucTheCoSo <|-- DoiTuongNguoiCoSo
    ThucTheCoSo <|-- Thuoc
    ThucTheCoSo <|-- QuyDoiDonViThuoc
    ThucTheCoSo <|-- LoThuoc
    ThucTheCoSo <|-- ChiTietPhieuNhap
    ThucTheCoSo <|-- ChiTietPhieuXuatHuy
    ThucTheCoSo <|-- ChiTietHoaDon
    ThucTheCoSo <|-- ChiTietPhieuDoiTra
    ThucTheCoSo <|-- KhuyenMai

    ChungTuCoSo <|-- PhieuNhap
    ChungTuCoSo <|-- PhieuXuatHuy
    ChungTuCoSo <|-- PhieuThanhToanCongNo
    ChungTuCoSo <|-- HoaDon
    ChungTuCoSo <|-- PhieuDoiTra

    DoiTuongNguoiCoSo <|-- NguoiDung
    DoiTuongNguoiCoSo <|-- NhaCungCap
    DoiTuongNguoiCoSo <|-- KhachHang

    %% 2. REALIZATION (Hien thuc Interface)
    IDichVuKho <|.. DichVuKho
    IDichVuTruyVanKho <|.. DichVuKho
    IChienLuocGiamGiaStrategy <|.. ChienLuocKhongGiamGiaStrategy
    IChienLuocGiamGiaStrategy <|.. ChienLuocGiamTheoHangThanhVienStrategy
    IChienLuocGiamGiaStrategy <|.. ChienLuocGiamTheoDonLonStrategy
    IChienLuocGiamGiaStrategy <|.. ChienLuocGiamTheoKhuyenMaiStrategy
    IBoXuatBaoCao <|.. BoXuatExcel
    IBoXuatBaoCao <|.. BoXuatPdf
    ITrucSuKienNhaThuoc <|.. TrucSuKienNhaThuoc
    IBoQuanSatSuKien <|.. QuanSatTonThapObserver
    IBoQuanSatSuKien <|.. QuanSatCanHanObserver
    IBoQuanSatSuKien <|.. QuanSatDashboardObserver
    IDonViCongViec <|.. DonViCongViecSql
    IBoBamMatKhau <|.. BoBamMatKhauPbkdf2

    %% 3. COMPOSITION (Hop thanh — vong doi chi tiet gan chat chung tu cha)
    PhieuNhap "1" *-- "1..*" ChiTietPhieuNhap : gom dong nhap
    PhieuXuatHuy "1" *-- "1..*" ChiTietPhieuXuatHuy : gom dong huy
    HoaDon "1" *-- "1..*" ChiTietHoaDon : gom dong hoa don
    PhieuDoiTra "1" *-- "1..*" ChiTietPhieuDoiTra : gom dong tra

    %% 4. AGGREGATION (Tap hop — quan ly danh sach doi tuong doc lap)
    BoChonChienLuocGiamGia "1" o-- "*" IChienLuocGiamGiaStrategy : quan ly chien luoc
    NhaMayXuatBaoCaoFactory "1" o-- "*" IBoXuatBaoCao : dang ky bo xuat
    TrucSuKienNhaThuoc "1" o-- "*" IBoQuanSatSuKien : luu danh sach subscriber

    %% 5. ASSOCIATION (Ket hop — tham chieu mien / FK CSDL)
    Thuoc "1" --> "*" LoThuoc : co lo FEFO
    Thuoc "1" --> "*" QuyDoiDonViThuoc : quy doi DVT
    Thuoc "0..1" --> "*" KhuyenMai : muc tieu KM
    LoThuoc "1" --> "*" ChiTietPhieuXuatHuy : xuat huy lo
    NhaCungCap "1" --> "*" PhieuNhap : cung cap
    NhaCungCap "1" --> "*" PhieuThanhToanCongNo : thanh toan no
    KhachHang "0..1" --> "*" HoaDon : mua hang
    HoaDon "1" --> "*" PhieuDoiTra : hoa don goc
    ChienLuocGiamTheoKhuyenMaiStrategy "1" --> "1" KhuyenMai : boc quy tac KM

    %% 6. DEPENDENCY (Phu thuoc — DI qua Interface / tham so phuong thuc)
    ThanhToanFacade ..> IDichVuKho : tru / hoan kho FEFO
    ThanhToanFacade ..> IDichVuTruyVanKho : tra cuu thuoc
    ThanhToanFacade ..> BoChonChienLuocGiamGia : chon Strategy
    ThanhToanFacade ..> IDonViCongViec : ACID transaction
    ThanhToanFacade ..> ITrucSuKienNhaThuoc : phat su kien
    ThanhToanFacade ..> INguoiDungHienTai : kiem tra RBAC
    DichVuDoiTra ..> IDichVuKho : hoan kho / bao loi
    DichVuDoiTra ..> IDonViCongViec : ACID transaction
    DichVuDoiTra ..> ITrucSuKienNhaThuoc : phat su kien
    BoKiemToanChungTu ..> ChungTuCoSo : kiem toan da hinh LSP
    DichVuKho ..> BoPhanBoFefo : phan bo FEFO/FIFO
    DichVuKho ..> ITrucSuKienNhaThuoc : phat SuKienTonKhoThayDoi
    DichVuNhapHang ..> IDonViCongViec : ACID transaction
    DichVuXuatHuyKho ..> IDonViCongViec : ACID transaction
    DichVuThanhToanCongNo ..> IDonViCongViec : ACID transaction
    NguoiDung ..> IBoBamMatKhau : bam & xac thuc
```

---

## 3. Bảng chú thích 6 loại quan hệ chuẩn UML (Tiêu chí `4.1`)

| # | Loại quan hệ UML | Ký hiệu Mermaid | Cặp lớp / interface minh chứng thực tế | Bằng chứng trong mã nguồn / CSDL |
| :-: | :--- | :---: | :--- | :--- |
| **1** | **Kế thừa** (*Inheritance / Generalization*) | `<\|--` | `ThucTheCoSo`, `ChungTuCoSo` → `PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`, `HoaDon`, `PhieuDoiTra`; `DoiTuongNguoiCoSo` → `NguoiDung`, `NhaCungCap`, `KhachHang` | Hai cây kế thừa trừu tượng dùng chung TV1–TV2 ([`ChungTuCoSo.cs`](../../src/NhaThuoc.DungChung/MienNghiepVu/ChungTuCoSo.cs), [`DoiTuongNguoiCoSo.cs`](../../src/NhaThuoc.DungChung/MienNghiepVu/DoiTuongNguoiCoSo.cs)) |
| **2** | **Hiện thực** (*Realization*) | `<\|..` | `IDichVuKho`/`IDichVuTruyVanKho` ← `DichVuKho`; `IChienLuocGiamGiaStrategy` ← 4 lớp giảm giá; `IBoXuatBaoCao` ← `BoXuatExcel`/`BoXuatPdf`; `ITrucSuKienNhaThuoc` ← `TrucSuKienNhaThuoc`; `IBoQuanSatSuKien` ← 3 Observer; `IDonViCongViec` ← `DonViCongViecSql`; `IBoBamMatKhau` ← `BoBamMatKhauPbkdf2` | Đảm bảo DIP — lõi nghiệp vụ chỉ phụ thuộc Abstraction trong `NhaThuoc.DungChung` |
| **3** | **Hợp thành** (*Composition*) | `*--` | `PhieuNhap *-- ChiTietPhieuNhap`; `PhieuXuatHuy *-- ChiTietPhieuXuatHuy`; `HoaDon *-- ChiTietHoaDon`; `PhieuDoiTra *-- ChiTietPhieuDoiTra` | Danh sách `_items` `private readonly List<T>` khởi tạo nội bộ trong chứng từ cha, expose qua `IReadOnlyList<T>`, dòng chi tiết không tồn tại độc lập ngoài chứng từ |
| **4** | **Tập hợp** (*Aggregation*) | `o--` | `BoChonChienLuocGiamGia o-- IChienLuocGiamGiaStrategy`; `NhaMayXuatBaoCaoFactory o-- IBoXuatBaoCao`; `TrucSuKienNhaThuoc o-- IBoQuanSatSuKien` | Các Strategy / Exporter / Observer được khởi tạo độc lập tại [`CauHinhPhuThuoc.cs`](../../src/NhaThuoc.WebApi/TiemPhuThuoc/CauHinhPhuThuoc.cs) rồi đăng ký vào tập hợp qua Constructor / `Subscribe()` |
| **5** | **Kết hợp** (*Association*) | `-->` | `Thuoc --> LoThuoc`; `Thuoc --> QuyDoiDonViThuoc`; `Thuoc --> KhuyenMai`; `NhaCungCap --> PhieuNhap`; `NhaCungCap --> PhieuThanhToanCongNo`; `KhachHang --> HoaDon`; `HoaDon --> PhieuDoiTra`; `LoThuoc --> ChiTietPhieuXuatHuy`; `ChienLuocGiamTheoKhuyenMaiStrategy --> KhuyenMai` | Tương ứng khóa ngoại thực tế trong [`01_TaoLuocDo_3NF.sql`](../../Database/01_TaoLuocDo_3NF.sql) & [`03_BoSungQuyDoiDonViVaDinhMuc.sql`](../../Database/03_BoSungQuyDoiDonViVaDinhMuc.sql) |
| **6** | **Phụ thuộc** (*Dependency*) | `..>` | `ThanhToanFacade ..> IDichVuKho`, `IDichVuTruyVanKho`, `BoChonChienLuocGiamGia`, `IDonViCongViec`, `ITrucSuKienNhaThuoc`, `INguoiDungHienTai`; `DichVuDoiTra ..> IDichVuKho`; `BoKiemToanChungTu ..> ChungTuCoSo`; `DichVuKho ..> BoPhanBoFefo`; `NguoiDung ..> IBoBamMatKhau` | Constructor Injection (100% Interface ở biên TV1↔TV2) và tham số phương thức (`BoKiemToanChungTu.GenerateAuditSummary(IEnumerable<ChungTuCoSo>)`, `NguoiDung.XacThucMatKhau(..., IBoBamMatKhau)`) |

---

## 4. Phân định sở hữu & Kiểm chứng OOP / SOLID / LSP (Tiêu chí `4.4`, `4.5`)

| Nhóm sở hữu | Lớp / Interface | Vai trò & Bất biến đóng gói (*Encapsulation*) | Tệp nguồn |
| :---: | :--- | :--- | :--- |
| **`[Shared]`** | `ThucTheCoSo`, `ChungTuCoSo`, `DoiTuongNguoiCoSo` | Khung trừu tượng dùng chung TV1–TV2; `protected set`, `EnsureStatus(...)` State Guard | `src/NhaThuoc.DungChung/MienNghiepVu/` |
| **`[Shared]`** | `Thuoc`, `QuyDoiDonViThuoc`, `NguoiDung` | Miền chung: validate giá > 0, hệ số quy đổi ≥ 1, hash mật khẩu (`[JsonIgnore]`), khóa/mở khóa tài khoản | `src/NhaThuoc.DungChung/MienNghiepVu/` |
| **`[Shared]`** | `IDichVuKho`, `IDichVuTruyVanKho`, `IDonViCongViec`, `ITrucSuKienNhaThuoc`, `IBoQuanSatSuKien`, `IBoXuatBaoCao`, `IBoBamMatKhau`, `INguoiDungHienTai` | Hợp đồng ISP nhỏ gọn & ranh giới DIP giữa TV1, TV2, Infrastructure và WebApi | `src/NhaThuoc.DungChung/HopDong/`, `BaoMat/` |
| **`[TV2]`** | `NhaCungCap`, `LoThuoc`, `PhieuNhap`, `ChiTietPhieuNhap`, `PhieuXuatHuy`, `ChiTietPhieuXuatHuy`, `PhieuThanhToanCongNo` | Nghiệp vụ kho, lô FEFO, nhập/xuất hủy, công nợ NCC (0 public setter, `IReadOnlyList<T>` cho `_items`) | `src/NhaThuoc.KhoThuoc/MienNghiepVu/` |
| **`[TV2]`** | `BoPhanBoFefo`, `DichVuKho`, `DichVuNhapHang`, `DichVuXuatHuyKho`, `DichVuThanhToanCongNo`, `BoKiemToanChungTu` | Phân bổ FEFO/FIFO, giao dịch nhập/hủy/trả nợ ACID, kiểm toán đa hình chứng từ xuyên phân hệ | `src/NhaThuoc.KhoThuoc/DichVu/` |
| **`[TV2]`** | `NhaMayXuatBaoCaoFactory`, `QuanSatTonThapObserver`, `QuanSatCanHanObserver` | Factory Method xuất báo cáo + Observer cảnh báo tồn thấp / cận hạn | `src/NhaThuoc.KhoThuoc/MauThietKe/` |
| **`[TV1]`** | `KhachHang`, `HoaDon`, `ChiTietHoaDon`, `PhieuDoiTra`, `ChiTietPhieuDoiTra`, `KhuyenMai` | Tích điểm & hạng thành viên, hóa đơn snapshot giá lịch sử (BR08), hủy ≤ 24h (BR09), đổi trả (BR15), khuyến mãi (BR14) | `src/NhaThuoc.BanHang/MienNghiepVu/` |
| **`[TV1]`** | `IChienLuocGiamGiaStrategy`, `ChienLuocKhongGiamGiaStrategy`, `ChienLuocGiamTheoHangThanhVienStrategy`, `ChienLuocGiamTheoDonLonStrategy`, `ChienLuocGiamTheoKhuyenMaiStrategy`, `BoChonChienLuocGiamGia` | Strategy Pattern tính giảm giá động tại Runtime (không `if/else` cứng) | `src/NhaThuoc.BanHang/MauThietKe/` |
| **`[TV1]`** | `TrucSuKienNhaThuoc`, `QuanSatDashboardObserver`, `ThanhToanFacade`, `DichVuDoiTra` | Event Bus nội bộ, Observer KPI doanh thu, Facade điều phối bán/hủy & đổi/trả liên phân hệ qua `IDichVuKho` | `src/NhaThuoc.BanHang/MauThietKe/`, `DichVu/` |
| **`[Infrastructure]`** | `DonViCongViecSql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` | Cài đặt chi tiết SQL Server ACID Transaction, ClosedXML, QuestPDF Unicode, PBKDF2-SHA256 | `src/NhaThuoc.HaTang/` |

### Chứng minh Cross-Module LSP (`4.4`)
1. **Cây #1 — `ChungTuCoSo`:** [`BoKiemToanChungTu`](../../src/NhaThuoc.KhoThuoc/DichVu/BoKiemToanChungTu.cs) (thuộc **TV2**) nhận `IEnumerable<ChungTuCoSo>` và gọi đa hình `ValidateBusinessInvariants()`, `GetLedgerSummary()`, `CalculateTotalAmount()` trên cả chứng từ **TV2** (`PhieuNhap`, `PhieuXuatHuy`, `PhieuThanhToanCongNo`) lẫn chứng từ **TV1** (`HoaDon`, `PhieuDoiTra`) mà **không có bất kỳ `is`/`as`/cast nào**.
2. **Cây #2 — `DoiTuongNguoiCoSo`:** `NguoiDung` (**Shared**), `NhaCungCap` (**TV2**) và `KhachHang` (**TV1**) đều thay thế được cho `DoiTuongNguoiCoSo` qua `GetDisplayProfile()` và `GetContactSummary()` với validation SĐT/Email thống nhất.

---

## 5. Ánh xạ 4 mẫu GoF & 2 điểm mở Live OCP (Tiêu chí `4.6`)

| Mẫu GoF | Nhóm GoF | Vai trò / Lớp thực tế | Chủ sở hữu & Cầu nối | Điểm mở Live OCP (0 sửa lớp cũ) |
| :--- | :--- | :--- | :---: | :--- |
| **Factory Method** | *Creational* | `NhaMayXuatBaoCaoFactory` → `IBoXuatBaoCao` (`BoXuatExcel`, `BoXuatPdf`) | `[TV2]` | Đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (VD: `CsvReportExporter`) |
| **Strategy** | *Behavioral* | `BoChonChienLuocGiamGia` → `IChienLuocGiamGiaStrategy` (`ChienLuocKhongGiamGia`, `GiamTheoHangThanhVien`, `GiamTheoDonLon`, `GiamTheoKhuyenMai`) | `[TV1]` | Đăng ký thêm 1 dòng trong `CauHinhPhuThuoc.cs` (VD: `HolidayDiscountStrategy`) |
| **Observer** | *Behavioral* | `ITrucSuKienNhaThuoc` (`TrucSuKienNhaThuoc`) → `QuanSatTonThapObserver`, `QuanSatCanHanObserver`, `QuanSatDashboardObserver` | **Cầu nối `TV1 ↔ TV2`** | Tạo Observer mới cài đặt `IBoQuanSatSuKien<TEvent>` và `Subscribe()` |
| **Facade** | *Structural* | `ThanhToanFacade` điều phối `IDichVuKho` (TV2) + `BoChonChienLuocGiamGia` + `IKhoHoaDon` + `IKhoKhachHang` + `IDonViCongViec` + `ITrucSuKienNhaThuoc` | **Cầu nối `TV1 → TV2`** | Thay đổi cài đặt `IDichVuKho` / `IChienLuocGiamGiaStrategy` không sửa Facade |

> **Lưu ý kiểm toán ngược (`B → A`):** Các phương thức dài nhiều tham số (như `UpdateDetails`, `UpdateProfile`, `ExecuteSaleTransaction`) được hiển thị đúng tên và tham số cốt lõi trên sơ đồ; khi kiểm toán chi tiết từng tham số tùy chọn (`optional = null`), đối chiếu trực tiếp tệp `.cs` tương ứng ở bảng Mục 4.
