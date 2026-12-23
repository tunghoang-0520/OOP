using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Xunit;

namespace Pharmacy.UnitTests.Inventory;

/// <summary>
/// Unit tests covering DisposalReceipt and DisposalReceiptItem domain invariants and BR04 dual control.
/// </summary>
public sealed class DisposalReceiptDomainTests
{
    private static readonly DateTime FixedDate = new(2026, 6, 10, 10, 0, 0);

    private static DisposalReceipt CreateDraft(
        string code = "PXH-001",
        int createdByUserId = 10,
        string reason = "Hết hạn sử dụng",
        DisposalType type = DisposalType.ExpiredOrDamaged,
        int id = 1) =>
        new(
            disposalReceiptCode: code,
            documentDate: FixedDate,
            createdByUserId: createdByUserId,
            disposalReason: reason,
            status: DocumentStatus.Draft,
            notes: "Initial draft",
            id: id,
            createdAt: FixedDate,
            disposalType: type);

    [Fact]
    public void DisposalReceipt_Constructor_WithEmptyReason_ThrowsValidationDomainException()
    {
        Assert.Throws<ValidationDomainException>(() =>
            new DisposalReceipt("PXH-001", FixedDate, 10, "   "));
    }

    [Fact]
    public void DisposalReceipt_Constructor_WithInvalidDisposalType_ThrowsValidationDomainException()
    {
        Assert.Throws<ValidationDomainException>(() =>
            new DisposalReceipt("PXH-001", FixedDate, 10, "Lý do hợp lệ", disposalType: (DisposalType)99));
    }

    [Theory]
    [InlineData("PXH-RT-20260610-01", true)]
    [InlineData("pxh-rt-001", true)]
    [InlineData("PXH-20260610-01", false)]
    public void DisposalReceipt_IsFromDefectiveReturn_ChecksCodePrefix(string code, bool expected)
    {
        var receipt = CreateDraft(code: code);
        Assert.Equal(expected, receipt.IsFromDefectiveReturn);
    }

    [Theory]
    [InlineData(0, 10, 1000)]
    [InlineData(1, 0, 1000)]
    [InlineData(1, -5, 1000)]
    [InlineData(1, 10, 0)]
    [InlineData(1, 10, -100)]
    public void DisposalReceiptItem_Constructor_WithInvalidValues_ThrowsValidationDomainException(
        int batchId,
        int qty,
        decimal cost)
    {
        Assert.Throws<ValidationDomainException>(() => new DisposalReceiptItem(batchId, qty, cost));
    }

    [Fact]
    public void DisposalReceipt_AddDuplicateBatch_ThrowsBusinessRuleException()
    {
        // Arrange
        var receipt = CreateDraft();
        receipt.AddLineItem(batchId: 101, disposedQuantity: 15, historicalCostPrice: 2000m, now: FixedDate);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() =>
            receipt.AddLineItem(batchId: 101, disposedQuantity: 5, historicalCostPrice: 2000m, now: FixedDate));
    }

    [Fact]
    public void DisposalReceipt_UpdateReasonTypeAndLines_InDraft_UpdatesLossAmount()
    {
        // Arrange
        var receipt = CreateDraft();
        receipt.AddLineItem(1, 10, 3000m, FixedDate);
        receipt.AddLineItem(2, 5, 4000m, FixedDate);

        // Act
        receipt.UpdateReason("Thu hồi theo công văn Bộ Y tế", FixedDate.AddMinutes(5));
        receipt.UpdateDisposalType(DisposalType.MinistryRecall, FixedDate.AddMinutes(5));
        receipt.UpdateLineItem(1, 20, FixedDate.AddMinutes(10));
        receipt.RemoveLineItem(2, FixedDate.AddMinutes(10));

        // Assert
        Assert.Equal("Thu hồi theo công văn Bộ Y tế", receipt.DisposalReason);
        Assert.Equal(DisposalType.MinistryRecall, receipt.DisposalType);
        Assert.Single(receipt.Items);
        Assert.Equal(60000m, receipt.CalculateTotalAmount());
    }

    [Fact]
    public void DisposalReceipt_UpdateOrRemoveMissingBatch_ThrowsValidationDomainException()
    {
        // Arrange
        var receipt = CreateDraft();

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() => receipt.UpdateLineItem(999, 5));
        Assert.Throws<ValidationDomainException>(() => receipt.RemoveLineItem(999));
    }

    [Fact]
    public void DisposalReceipt_Approve_BySameUserAsCreator_ThrowsBusinessRuleException()
    {
        // Arrange — BR04 separation of duties
        var receipt = CreateDraft(createdByUserId: 10);
        receipt.AddLineItem(1, 10, 5000m, FixedDate);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => receipt.Approve(approvedByUserId: 10, now: FixedDate.AddHours(1)));
        Assert.Equal(DocumentStatus.Draft, receipt.Status);
    }

    [Fact]
    public void DisposalReceipt_Approve_WithoutLineItems_ThrowsBusinessRuleException()
    {
        // Arrange
        var receipt = CreateDraft(createdByUserId: 10);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => receipt.Approve(approvedByUserId: 1, now: FixedDate.AddHours(1)));
    }

    [Fact]
    public void DisposalReceipt_Approve_WithInvalidApproverId_ThrowsValidationDomainException()
    {
        // Arrange
        var receipt = CreateDraft(createdByUserId: 10);
        receipt.AddLineItem(1, 10, 5000m, FixedDate);

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() => receipt.Approve(approvedByUserId: 0, now: FixedDate.AddHours(1)));
    }

    [Fact]
    public void DisposalReceipt_Approve_ByDifferentUser_CompletesAndLocksMutations()
    {
        // Arrange
        var receipt = CreateDraft(createdByUserId: 10);
        receipt.AddLineItem(1, 10, 2500m, FixedDate);
        receipt.AddLineItem(2, 4, 5000m, FixedDate);
        var approveTime = FixedDate.AddHours(2);

        // Act
        receipt.Approve(approvedByUserId: 1, now: approveTime);

        // Assert
        Assert.Equal(DocumentStatus.Completed, receipt.Status);
        Assert.Equal(1, receipt.ApprovedByUserId);
        Assert.Equal(approveTime, receipt.ApprovedAt);
        Assert.Equal(45000m, receipt.CalculateTotalAmount());

        Assert.Throws<InvalidStateTransitionException>(() => receipt.UpdateReason("Changed"));
        Assert.Throws<InvalidStateTransitionException>(() => receipt.UpdateDisposalType(DisposalType.InternalUse));
        Assert.Throws<InvalidStateTransitionException>(() => receipt.AddLineItem(3, 1, 1000m));
        Assert.Throws<InvalidStateTransitionException>(() => receipt.Cancel("Too late"));
    }

    [Fact]
    public void DisposalReceipt_CancelAndGetLedgerSummary_ReturnsExpectedSummary()
    {
        // Arrange
        var receipt = CreateDraft(code: "PXH-SUMMARY");
        receipt.AddLineItem(1, 8, 1500m, FixedDate);

        // Act
        var summaryBeforeCancel = receipt.GetLedgerSummary();
        receipt.Cancel("Nhập nhầm lô", FixedDate.AddMinutes(30));

        // Assert
        Assert.Equal("PXH", summaryBeforeCancel.DocumentTypeCode);
        Assert.Equal("PXH-SUMMARY", summaryBeforeCancel.DocumentCode);
        Assert.Equal(12000m, summaryBeforeCancel.TotalAmount);
        Assert.Equal(1, summaryBeforeCancel.LineCount);
        Assert.Equal(DocumentStatus.Cancelled, receipt.Status);
        Assert.Contains("Nhập nhầm lô", receipt.Notes);
    }
}
