using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA cho Đơn thuốc Bác sĩ Rx &amp; Quy tắc BR06 (UT15–UT16).
/// Phủ BVA hạn 5 ngày vs 6 ngày (diệt đột biến &gt; 5 thành &gt;= 5), đối chiếu SL kê &amp; chặn thiếu đơn Rx.
/// </summary>
public sealed class PrescriptionTests
{
    [Fact]
    public void UT15_DonThuoc_IsValidForDispensing_Enforces5DayBoundary()
    {
        // Arrange — Ngày kê đơn: 01/11/2026 -> Hạn hợp lệ tối đa 5 ngày: 06/11/2026; từ 07/11/2026 (ngày thứ 6) bị chặn
        var issueDate = new DateTime(2026, 11, 1);
        var prescription = new Prescription(
            prescriptionCode: "DT-UT15-001",
            customerId: 2,
            createdByUserId: 3,
            prescribingDoctor: "BS. Nguyễn Hùng Cường",
            medicalFacility: "Bệnh viện Bạch Mai",
            diagnosis: "Viêm phế quản cấp",
            prescriptionDate: issueDate);
        prescription.AddPrescribedDrug(drugId: 8, prescribedQuantity: 2, dosage: "Uống 1 viên x 2 lần/ngày");

        var dayBeforeIssue = new DateTime(2026, 10, 31);
        var dayZero = new DateTime(2026, 11, 1);
        var dayFiveBoundary = new DateTime(2026, 11, 6);  // Biên hợp lệ cuối cùng (elapsedDays == 5)
        var daySixExpired = new DateTime(2026, 11, 7);    // Quá hạn (elapsedDays == 6 > 5)

        // Act & Assert
        Assert.Equal(new DateTime(2026, 11, 6), prescription.ExpiryDate);
        Assert.False(prescription.IsValidForDispensing(dayBeforeIssue));
        Assert.True(prescription.IsValidForDispensing(dayZero));

        // Biên ngày thứ 5: phải HỢP LỆ (diệt đột biến đổi > 5 thành >= 5)
        Assert.False(prescription.IsExpired(dayFiveBoundary));
        Assert.True(prescription.IsValidForDispensing(dayFiveBoundary));
        prescription.EnsureValidForDispensing(dayFiveBoundary);

        // Biên ngày thứ 6: phải HẾT HẠN và ném BusinessRuleException
        Assert.True(prescription.IsExpired(daySixExpired));
        Assert.False(prescription.IsValidForDispensing(daySixExpired));
        Assert.Throws<BusinessRuleException>(() => prescription.EnsureValidForDispensing(daySixExpired));
    }

    [Fact]
    public void UT16_DonThuoc_ValidateMatchesSaleItems_BlocksMissingPrescriptionWrongDrugAndExceededQuantity()
    {
        // Arrange 1 — Đơn thuốc hợp lệ kê Thuốc #8 (SL 2) và Thuốc #14 (SL 3)
        var issueDate = new DateTime(2026, 11, 20);
        var dispenseDate = new DateTime(2026, 11, 22);
        var prescription = new Prescription(
            prescriptionCode: "DT-UT16-001",
            customerId: 6,
            createdByUserId: 3,
            prescribingDoctor: "BS. Phạm Văn Khoa",
            medicalFacility: "PK Đa khoa Medlatec",
            diagnosis: "Viêm xoang cấp",
            prescriptionDate: issueDate);
        prescription.AddPrescribedDrug(drugId: 8, prescribedQuantity: 2, dosage: "Uống 2 lần/ngày");
        prescription.AddPrescribedDrug(drugId: 14, prescribedQuantity: 3, dosage: "Uống buổi sáng");

        // Act & Assert 1 — BVA mua đúng bằng số lượng kê (2 và 3) -> HỢP LỆ
        prescription.ValidateMatchesSaleItems(new Dictionary<int, int> { [8] = 2, [14] = 3 }, dispenseDate);

        // Act & Assert 2 — BVA mua vượt số lượng kê 1 đơn vị (SL = 3 > 2) -> chặn bằng BusinessRuleException (BR06)
        Assert.Throws<BusinessRuleException>(() =>
            prescription.ValidateMatchesSaleItems(new Dictionary<int, int> { [8] = 3 }, dispenseDate));

        // Act & Assert 3 — Mua thuốc Rx #9 không nằm trong đơn thuốc -> chặn bằng BusinessRuleException (BR06)
        Assert.Throws<BusinessRuleException>(() =>
            prescription.ValidateMatchesSaleItems(new Dictionary<int, int> { [9] = 1 }, dispenseDate));

        // Act & Assert 4 — Sau khi MarkFulfilled, cấm dùng lại đơn đã cấp phát -> InvalidStateTransitionException
        prescription.MarkFulfilled(dispenseDate);
        Assert.Equal(PrescriptionStatus.Fulfilled, prescription.PrescriptionStatus);
        Assert.Throws<InvalidStateTransitionException>(() =>
            prescription.ValidateMatchesSaleItems(new Dictionary<int, int> { [8] = 1 }, dispenseDate));

        // Arrange & Act & Assert 5 — Bán thuốc IsPrescriptionOnly=true nhưng thiếu PrescriptionId qua Facade -> chặn ngay trước khi mở Transaction!
        var inventoryServiceMock = new Mock<IInventoryService>(MockBehavior.Strict);
        var queryServiceMock = new Mock<IInventoryQueryService>();
        queryServiceMock
            .Setup(q => q.GetDrugInfo(8))
            .Returns(new DrugSummaryDto(8, "TH008", "Augmentin 1g (Rx)", 1, "Amoxicillin", "Hộp", 240_000m, 15, IsPrescriptionOnly: true, TotalAvailableStock: 20, IsActive: true));

        var uowMock = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ Hoa", UserRole.Pharmacist);

        var facade = new PharmacyCheckoutFacade(
            inventoryService: inventoryServiceMock.Object,
            inventoryQueryService: queryServiceMock.Object,
            invoiceRepo: Mock.Of<IInvoiceRepository>(),
            prescriptionRepo: Mock.Of<IPrescriptionRepository>(),
            customerRepo: Mock.Of<ICustomerRepository>(),
            discountStrategyResolver: new DiscountStrategyResolver([new NoDiscountStrategy()]),
            uow: uowMock.Object,
            eventBus: Mock.Of<IPharmacyEventBus>(),
            userContext: userContext);

        Assert.Throws<BusinessRuleException>(() => facade.CompleteSale(new CompleteSaleRequest(
            InvoiceCode: "HD-UT16-MISSING-RX",
            Items: [new SaleItemRequest(DrugId: 8, Quantity: 1)],
            PrescriptionId: null,
            SaleDate: dispenseDate)));

        // Chắc chắn chưa hề mở transaction hay trừ kho TV1 khi thiếu đơn Rx
        uowMock.Verify(u => u.BeginTransaction(), Times.Never);
        inventoryServiceMock.Verify(s => s.AllocateAndDeductFefo(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<IUnitOfWork>()), Times.Never);
    }

    [Fact]
    public void UT34_PrescriptionService_UpdatePrescription_UpdatesPendingEnforcesBr07AllergyAndBlocksNonPending()
    {
        // Arrange — Đơn thuốc Pending hợp lệ cho KH003 dị ứng Penicillin
        var initialDate = new DateTime(2026, 11, 20);
        var updatedDate = new DateTime(2026, 11, 22);
        var existingPending = new Prescription(
            prescriptionCode: "DT-UT34-001",
            customerId: 3,
            createdByUserId: 3,
            prescribingDoctor: "BS. Trần Cũ",
            medicalFacility: "BV Bạch Mai",
            diagnosis: "Tăng huyết áp",
            prescriptionDate: initialDate,
            id: 41);
        existingPending.AddPrescribedDrug(7, 2, "Sáng 1 viên");

        var fulfilledRx = new Prescription(
            prescriptionCode: "DT-UT34-DONE",
            customerId: 3,
            createdByUserId: 3,
            prescribingDoctor: "BS. Đã Cấp",
            medicalFacility: "BV Việt Đức",
            diagnosis: "Viêm họng",
            prescriptionDate: initialDate,
            prescriptionStatus: PrescriptionStatus.Fulfilled,
            id: 42);
        fulfilledRx.LoadExistingLineItem(new PrescriptionItem(42, 7, 1, "Sáng 1 viên"));

        var allergicCustomer = new Customer("KH003", "Lê Minh Cường", allergyHistory: "Penicillin", id: 3);
        var safeDrug = new DrugSummaryDto(8, "TH008", "Losartan 50mg", 2, "Losartan Potassium", "Hộp", 72_000m, 10, true, 30, true);
        var betaLactamDrug = new DrugSummaryDto(4, "TH004", "Amoxicillin 500mg", 1, "Amoxicillin", "Hộp", 55_000m, 15, true, 40, true);

        var rxRepoMock = new Mock<IPrescriptionRepository>(MockBehavior.Strict);
        rxRepoMock.Setup(r => r.GetById(41, null)).Returns(existingPending);
        rxRepoMock.Setup(r => r.GetById(42, null)).Returns(fulfilledRx);
        rxRepoMock.Setup(r => r.Update(existingPending, null));

        var customerRepoMock = new Mock<ICustomerRepository>(MockBehavior.Strict);
        customerRepoMock.Setup(r => r.GetById(3, null)).Returns(allergicCustomer);

        var queryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        queryMock.Setup(q => q.GetDrugInfo(8)).Returns(safeDrug);
        queryMock.Setup(q => q.GetDrugInfo(4)).Returns(betaLactamDrug);

        var userContext = new CurrentUserContext();
        userContext.SetCurrentUser(3, "banhang01", "Lê Dược Sĩ", UserRole.Pharmacist);

        var service = new PrescriptionService(rxRepoMock.Object, customerRepoMock.Object, queryMock.Object, userContext);

        // Act & Assert 1 — BR07+ chặn cập nhật đơn Pending khi thêm thuốc Amoxicillin cho KH dị ứng Penicillin
        Assert.Throws<AllergyConflictException>(() =>
            service.UpdatePrescription(
                prescriptionId: 41,
                prescribingDoctor: "BS. Mới",
                medicalFacility: "BV Bạch Mai",
                diagnosis: "Viêm phổi",
                prescriptionDate: updatedDate,
                items: [new PrescriptionItemInput(4, 2, "2 viên/ngày")],
                notes: "Thử kê thuốc dị ứng chéo"));
        rxRepoMock.Verify(r => r.Update(It.IsAny<Prescription>(), null), Times.Never);
        Assert.Single(existingPending.Items);
        Assert.Equal(7, existingPending.Items[0].DrugId);

        // Act & Assert 2 — Chặn sửa đơn đã Fulfilled (State Guard)
        Assert.Throws<InvalidStateTransitionException>(() =>
            service.UpdatePrescription(
                prescriptionId: 42,
                prescribingDoctor: "BS. Sửa trái phép",
                medicalFacility: "BV Việt Đức",
                diagnosis: "Sửa đơn đã cấp",
                prescriptionDate: updatedDate,
                items: [new PrescriptionItemInput(8, 2, "1 viên/ngày")]));

        // Act & Assert 3 — RBAC chặn WarehouseManager sửa đơn thuốc Rx
        var warehouseContext = new CurrentUserContext();
        warehouseContext.SetCurrentUser(2, "kho01", "Thủ kho", UserRole.WarehouseManager);
        var warehouseService = new PrescriptionService(rxRepoMock.Object, customerRepoMock.Object, queryMock.Object, warehouseContext);
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            warehouseService.UpdatePrescription(41, "BS. A", "BV B", "CĐ C", updatedDate, [new PrescriptionItemInput(8, 1, "1v")]));

        // Act & Assert 4 — Happy path: Pharmacist cập nhật đơn Pending với thuốc an toàn Losartan
        Prescription updated = service.UpdatePrescription(
            prescriptionId: 41,
            prescribingDoctor: "BS. Phạm Văn Mới",
            medicalFacility: "BV Tim Hà Nội",
            diagnosis: "Tăng huyết áp giai đoạn 2",
            prescriptionDate: updatedDate,
            items: [new PrescriptionItemInput(8, 5, "Sáng 1 viên", "Uống sau ăn sáng")],
            notes: "Đã điều chỉnh liều theo tái khám",
            updatedAt: updatedDate);

        Assert.Equal("BS. Phạm Văn Mới", updated.PrescribingDoctor);
        Assert.Equal("BV Tim Hà Nội", updated.MedicalFacility);
        Assert.Equal(updatedDate.AddDays(Prescription.DefaultValidityDays), updated.ExpiryDate);
        PrescriptionItem item = Assert.Single(updated.Items);
        Assert.Equal(8, item.DrugId);
        Assert.Equal(5, item.PrescribedQuantity);
        rxRepoMock.Verify(r => r.Update(existingPending, null), Times.Once);
    }
}
