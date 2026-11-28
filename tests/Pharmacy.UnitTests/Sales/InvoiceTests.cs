using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA cho thực thể Rich Domain Invoice (UT11–UT14: BR08, BR09, Cross-Module LSP).
/// 0 phụ thuộc DB, dùng hằng số decimal tính tay (5/5 Test Quality Gates).
/// </summary>
public sealed class InvoiceTests
{
    private static readonly DateTime BaseSaleTime = new(2026, 11, 20, 10, 0, 0);

    [Fact]
    public void UT11_HoaDon_CalculateTotalsAndGrossProfit_MatchesHandCalculatedSnapshots()
    {
        // Arrange — 2 dòng thuốc với giá bán & giá vốn lịch sử khác nhau:
        // Dòng 1: 3 * 240,000 = 720,000 (vốn: 3 * 170,000 = 510,000)
        // Dòng 2: 5 * 25,000  = 125,000 (vốn: 5 * 15,000  = 75,000)
        // Tạm tính = 845,000; Giảm giá = 45,000 -> Tổng thanh toán = 800,000; COGS = 585,000 -> Lợi nhuận gộp = 215,000
        var invoice = new Invoice(
            invoiceCode: "HD-UT11-001",
            documentDate: BaseSaleTime,
            createdByUserId: 3,
            customerId: 2,
            paymentMethod: PaymentMethod.BankTransfer);

        // Act
        invoice.AddLineItem(drugId: 8, batchId: 4, quantity: 3, historicalUnitPrice: 240_000m, historicalCostPrice: 170_000m, now: BaseSaleTime);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 5, historicalUnitPrice: 25_000m, historicalCostPrice: 15_000m, now: BaseSaleTime);
        invoice.ApplyDiscountAmount(45_000m, "MEMBER_TIER", BaseSaleTime);
        invoice.Complete(awardedPoints: 80, now: BaseSaleTime);

        BaseDocument polymorphicDoc = invoice;
        DocumentLedgerSummary ledger = polymorphicDoc.GetLedgerSummary();

        // Assert — đối chiếu hằng số tính tay tuyệt đối (không chép công thức sản phẩm)
        Assert.Equal(2, invoice.Items.Count);
        Assert.Equal(845_000m, invoice.Subtotal);
        Assert.Equal(45_000m, invoice.DiscountAmount);
        Assert.Equal(800_000m, invoice.TotalAmount);
        Assert.Equal(585_000m, invoice.CalculateTotalCostOfGoods());
        Assert.Equal(215_000m, invoice.CalculateGrossProfit());
        Assert.Equal(80, invoice.EarnedPoints);
        Assert.Equal(DocumentStatus.Completed, invoice.Status);

        // Kiểm chứng hợp đồng LSP qua lớp cha BaseDocument (0 cast)
        Assert.Equal("HD", polymorphicDoc.DocumentTypeCode);
        Assert.Equal(800_000m, polymorphicDoc.CalculateTotalAmount());
        Assert.Equal(2, ledger.LineCount);
        Assert.Equal(800_000m, ledger.TotalAmount);
        Assert.Equal(DocumentStatus.Completed, ledger.Status);
    }

    [Fact]
    public void UT12_HoaDon_ApplyDiscountAmount_RejectsNegativeAndExceedingSubtotalBoundaries()
    {
        // Arrange — Tạm tính = 4 * 50,000 = 200,000 VNĐ
        var invoice = new Invoice("HD-UT12-001", BaseSaleTime, createdByUserId: 3);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 4, historicalUnitPrice: 50_000m, historicalCostPrice: 30_000m, now: BaseSaleTime);

        // Act & Assert — BVA dưới 0 (-1) bị chặn bằng ValidationDomainException
        Assert.Throws<ValidationDomainException>(() => invoice.ApplyDiscountAmount(-1m, "NONE", BaseSaleTime));

        // Act & Assert — BVA vượt tạm tính (200,001 = Subtotal + 1) bị chặn bằng BusinessRuleException (BR08)
        Assert.Throws<BusinessRuleException>(() => invoice.ApplyDiscountAmount(200_001m, "BULK_ORDER", BaseSaleTime));

        // Act & Assert — Biên trên hợp lệ (giảm tối đa bằng đúng tạm tính = 200,000) -> TotalAmount = 0
        invoice.ApplyDiscountAmount(200_000m, "PROMO_FULL", BaseSaleTime);
        Assert.Equal(200_000m, invoice.DiscountAmount);
        Assert.Equal(0m, invoice.TotalAmount);

        // Act & Assert — Biên dưới hợp lệ (giảm 0) -> TotalAmount = 200,000
        invoice.ApplyDiscountAmount(0m, "NONE", BaseSaleTime);
        Assert.Equal(0m, invoice.DiscountAmount);
        Assert.Equal(200_000m, invoice.TotalAmount);
    }

    [Fact]
    public void UT13_HoaDon_Cancel_WhenAlreadyCancelled_ThrowsInvalidStateTransitionException()
    {
        // Arrange
        var invoice = new Invoice("HD-UT13-001", BaseSaleTime, createdByUserId: 3);
        invoice.AddLineItem(drugId: 2, batchId: 2, quantity: 2, historicalUnitPrice: 32_000m, historicalCostPrice: 21_000m, now: BaseSaleTime);
        invoice.Complete(awardedPoints: 0, now: BaseSaleTime);

        DateTime firstCancelTime = BaseSaleTime.AddHours(2);
        invoice.Cancel(UserRole.Admin, actorUserId: 1, cancelTime: firstCancelTime, reason: "Khách yêu cầu hủy trong ngày");

        // Act & Assert — State Guard BR09 cấm hủy lần thứ hai
        InvalidStateTransitionException ex = Assert.Throws<InvalidStateTransitionException>(() =>
            invoice.Cancel(UserRole.Admin, actorUserId: 1, cancelTime: firstCancelTime.AddMinutes(5), reason: "Hủy lặp lần 2"));

        Assert.Equal("Cancelled", ex.CurrentState);
        Assert.Equal(DocumentStatus.Cancelled, invoice.Status);
        Assert.Equal("Khách yêu cầu hủy trong ngày", invoice.CancelReason);
    }

    [Fact]
    public void UT14_HoaDon_Cancel_Enforces24HourWindowBoundaryAndAdminRole()
    {
        // Arrange — 3 hóa đơn Completed giống hệt nhau để test độc lập các giá trị biên 24h01p vs 24h00p & 23h59p
        var invoiceOverdue = CreateCompletedInvoice("HD-UT14-OVERDUE", BaseSaleTime);
        var invoiceAtExactBoundary = CreateCompletedInvoice("HD-UT14-EXACT24H", BaseSaleTime);
        var invoiceWithinWindow = CreateCompletedInvoice("HD-UT14-23H59", BaseSaleTime);

        // Act & Assert 1 — Pharmacist không được hủy hóa đơn Completed (dù chỉ sau 1 giờ)
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            invoiceOverdue.Cancel(UserRole.Pharmacist, actorUserId: 3, cancelTime: BaseSaleTime.AddHours(1), reason: "DS tự hủy"));
        Assert.Equal(DocumentStatus.Completed, invoiceOverdue.Status);

        // Act & Assert 2 — BVA quá hạn 1 phút (24 giờ 01 phút) -> chặn bằng BusinessRuleException (BR09)
        DateTime overdueTime = BaseSaleTime.AddHours(24).AddMinutes(1);
        Assert.Throws<BusinessRuleException>(() =>
            invoiceOverdue.Cancel(UserRole.Admin, actorUserId: 1, cancelTime: overdueTime, reason: "Quá hạn 24h01p"));
        Assert.Equal(DocumentStatus.Completed, invoiceOverdue.Status);

        // Act & Assert 3 — BVA sát biên trong hạn (23 giờ 59 phút) -> cho phép Admin hủy
        DateTime withinTime = BaseSaleTime.AddHours(23).AddMinutes(59);
        invoiceWithinWindow.Cancel(UserRole.Admin, actorUserId: 1, cancelTime: withinTime, reason: "Hủy ở 23h59p");
        Assert.Equal(DocumentStatus.Cancelled, invoiceWithinWindow.Status);
        Assert.Equal(1, invoiceWithinWindow.CancelledByUserId);
        Assert.Equal(withinTime, invoiceWithinWindow.CancelledAt);

        // Act & Assert 4 — BVA đúng mốc 24 giờ 00 phút -> vẫn hợp lệ
        DateTime exactBoundaryTime = BaseSaleTime.AddHours(24);
        invoiceAtExactBoundary.Cancel(UserRole.Admin, actorUserId: 1, cancelTime: exactBoundaryTime, reason: "Hủy đúng mốc 24h00p");
        Assert.Equal(DocumentStatus.Cancelled, invoiceAtExactBoundary.Status);
    }

    private static Invoice CreateCompletedInvoice(string code, DateTime saleTime)
    {
        var invoice = new Invoice(code, saleTime, createdByUserId: 3, customerId: 2);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 4, historicalUnitPrice: 25_000m, historicalCostPrice: 15_000m, now: saleTime);
        invoice.Complete(awardedPoints: 10, now: saleTime);
        return invoice;
    }
}
