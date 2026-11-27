using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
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
}
