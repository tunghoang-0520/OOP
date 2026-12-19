using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA cho Customer (UT17: BR10 biên thăng hạng 99→100)
/// và GoF Strategy IDiscountStrategy + DiscountStrategyResolver (UT18: độ chính xác decimal &amp; biên 999,999 vs 1,000,000).
/// </summary>
public sealed class CustomerAndDiscountStrategyTests
{
    [Fact]
    public void UT17_KhachHang_PointsAndTierBoundaries_EnforcesBR10()
    {
        // Arrange — Khách hàng ở đúng biên dưới 99 điểm (Standard)
        var customer = new Customer(
            customerCode: "KH-UT17",
            fullName: "Phạm Hoàng Dũng",
            phoneNumber: "0912345678",
            loyaltyPoints: 99,
            id: 4);

        // Act & Assert 1 — BVA số tiền < 10,000đ (9,999đ -> 0 điểm) vẫn giữ 99 điểm Standard
        int zeroEarned = customer.EarnPoints(9_999m);
        Assert.Equal(0, zeroEarned);
        Assert.Equal(99, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.Standard, customer.MemberTier);

        // Act & Assert 2 — BVA biên 99 → 100 điểm (thanh toán 10,000đ -> +1 điểm) tự động thăng hạng Silver
        int oneEarned = customer.EarnPoints(10_000m);
        Assert.Equal(1, oneEarned);
        Assert.Equal(100, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.Silver, customer.MemberTier);

        // Act & Assert 3 — BVA thăng hạng Gold (500) và VIP (1000)
        customer.EarnPoints(4_000_000m); // +400 -> 500
        Assert.Equal(500, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.Gold, customer.MemberTier);

        customer.EarnPoints(5_000_000m); // +500 -> 1000
        Assert.Equal(1000, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.VIP, customer.MemberTier);

        // Act & Assert 4 — Trừ 1 điểm khi hủy đơn (1000 -> 999 hạ xuống Gold) và trừ vượt điểm hiện có không bao giờ âm
        int deductedOne = customer.DeductPoints(1);
        Assert.Equal(1, deductedOne);
        Assert.Equal(999, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.Gold, customer.MemberTier);

        int deductedRest = customer.DeductPoints(5_000);
        Assert.Equal(999, deductedRest);
        Assert.Equal(0, customer.LoyaltyPoints);
        Assert.Equal(CustomerTier.Standard, customer.MemberTier);
    }

    [Fact]
    public void UT18_DiscountStrategies_CalculateExactDecimalAmountsAndBoundaries()
    {
        // Arrange
        var noDiscount = new NoDiscountStrategy();
        var memberTier = new MemberTierDiscountStrategy();
        var bulkOrder = new BulkOrderDiscountStrategy();
        var resolver = new DiscountStrategyResolver([noDiscount, memberTier, bulkOrder]);

        var standardCustomer = new Customer("KH-STD", "KH Standard", loyaltyPoints: 50);
        var silverCustomer = new Customer("KH-SLV", "KH Silver", loyaltyPoints: 100);
        var goldCustomer = new Customer("KH-GLD", "KH Gold", loyaltyPoints: 500);
        var vipCustomer = new Customer("KH-VIP", "KH VIP", loyaltyPoints: 1000);

        var invoiceMidpoint = CreateDraftInvoiceWithSubtotal("HD-UT18-MID", 333_350m);
        var invoiceGold = CreateDraftInvoiceWithSubtotal("HD-UT18-GLD", 440_000m);
        var invoiceVip = CreateDraftInvoiceWithSubtotal("HD-UT18-VIP", 1_290_000m);
        var invoiceBelowBulk = CreateDraftInvoiceWithSubtotal("HD-UT18-999999", 999_999m);
        var invoiceAtBulk = CreateDraftInvoiceWithSubtotal("HD-UT18-1M", 1_000_000m);
        var invoiceAboveCap = CreateDraftInvoiceWithSubtotal("HD-UT18-5M", 5_000_000m);

        // Act & Assert 1 — NoDiscountStrategy
        Assert.Equal(0m, noDiscount.CalculateDiscount(invoiceVip, vipCustomer));

        // Act & Assert 2 — MemberTierDiscountStrategy (làm tròn decimal chuẩn MidpointRounding.AwayFromZero)
        // 333,350 * 3% = 10,000.5 -> AwayFromZero = 10,001 VNĐ
        Assert.Equal(0m, memberTier.CalculateDiscount(invoiceMidpoint, customer: null));
        Assert.Equal(0m, memberTier.CalculateDiscount(invoiceMidpoint, standardCustomer));
        Assert.Equal(10_001m, memberTier.CalculateDiscount(invoiceMidpoint, silverCustomer));
        Assert.Equal(22_000m, memberTier.CalculateDiscount(invoiceGold, goldCustomer));      // 440,000 * 5% = 22,000
        Assert.Equal(103_200m, memberTier.CalculateDiscount(invoiceVip, vipCustomer));      // 1,290,000 * 8% = 103,200

        // Act & Assert 3 — BulkOrderDiscountStrategy BVA: 999,999 -> 0; 1,000,000 -> 50,000; 5,000,000 (250k) -> trần 200,000
        Assert.Equal(0m, bulkOrder.CalculateDiscount(invoiceBelowBulk, null));
        Assert.Equal(50_000m, bulkOrder.CalculateDiscount(invoiceAtBulk, null));
        Assert.Equal(200_000m, bulkOrder.CalculateDiscount(invoiceAboveCap, null));

        // Act & Assert 4 — DiscountStrategyResolver (OCP dynamic lookup)
        Assert.Equal(3, resolver.GetAllStrategies().Count);
        Assert.Same(noDiscount, resolver.Resolve(null));
        Assert.Same(memberTier, resolver.Resolve("member_tier"));
        Assert.Same(bulkOrder, resolver.Resolve("BULK_ORDER"));
        Assert.Throws<ValidationDomainException>(() => resolver.Resolve("UNKNOWN_CODE"));
    }

    [Fact]
    public void StackedMemberTierAndPromotion_CalculatesSequentiallyAndResolvesViaPrefix()
    {
        // Arrange: Gold (5%), Promo 10% for orders >= 500,000đ, Subtotal = 500,000đ
        // Sequential: Member = 500,000 * 5% = 25,000 -> Remaining = 475,000
        // Eligibility MinOrderAmount (500,000) is checked against original Subtotal (500,000 >= 500,000 -> eligible!)
        // Promo = 475,000 * 10% = 47,500 -> Total discount = 72,500
        var goldCustomer = new Customer("KH-GLD", "KH Gold", phoneNumber: "0901234567", loyaltyPoints: 500);
        var saleDate = new DateTime(2026, 11, 20);
        var promo = new Promotion(
            promotionCode: "TET2026",
            programName: "Giảm 10% Tết",
            discountType: PromotionDiscountType.Percentage,
            discountValue: 10m,
            maxDiscountAmount: null,
            minOrderAmount: 500_000m,
            startDate: new DateTime(2026, 11, 1),
            endDate: new DateTime(2026, 11, 30),
            isActive: true);

        var promoRepo = new Mock<IPromotionRepository>();
        promoRepo.Setup(r => r.GetByCode("TET2026", null)).Returns(promo);

        var memberTier = new MemberTierDiscountStrategy();
        var resolver = new DiscountStrategyResolver([new NoDiscountStrategy(), memberTier], promoRepo.Object);

        IDiscountStrategy resolved = resolver.Resolve("MT+KM:TET2026");
        var invoice = CreateDraftInvoiceWithSubtotal("HD-STACK-01", 500_000m);

        // Act
        decimal discount = resolved.CalculateDiscount(invoice, goldCustomer);

        // Assert
        Assert.IsType<MemberTierAndPromotionDiscountStrategy>(resolved);
        Assert.Equal("MT+KM:TET2026", resolved.Code);
        Assert.Equal(72_500m, discount);
    }

    [Fact]
    public void CustomerService_GetByPhoneAndQuickCreate_WorksAndBlocksDuplicatePhone()
    {
        // Arrange
        var userContext = new Mock<ICurrentUserContext>();
        userContext.SetupGet(u => u.IsAuthenticated).Returns(true);
        userContext.SetupGet(u => u.UserId).Returns(1);
        userContext.SetupGet(u => u.Role).Returns(UserRole.Pharmacist);

        var existingCustomer = new Customer("KH001", "Nguyễn Văn A", phoneNumber: "0911222333", id: 10);
        var customerRepo = new Mock<ICustomerRepository>();
        customerRepo.Setup(r => r.GetByPhone("0911222333", null)).Returns(existingCustomer);
        customerRepo.Setup(r => r.GetByPhone("0988777666", null)).Returns((Customer?)null);
        customerRepo.Setup(r => r.GetByCode(It.IsAny<string>(), null)).Returns((Customer?)null);
        customerRepo.Setup(r => r.Insert(It.IsAny<Customer>(), null)).Returns(11);

        var service = new CustomerService(customerRepo.Object, userContext.Object);

        // Act & Assert 1: GetByPhone finds existing
        Customer? found = service.GetByPhone(" 0911222333 ");
        Assert.NotNull(found);
        Assert.Equal(10, found.Id);

        // Act & Assert 2: QuickCreateByPhone creates new customer
        Customer created = service.QuickCreateByPhone("0988777666", "Trần Thị B");
        Assert.Equal("0988777666", created.PhoneNumber);
        Assert.Equal("Trần Thị B", created.FullName);
        Assert.StartsWith("KH", created.CustomerCode);
        customerRepo.Verify(r => r.Insert(It.IsAny<Customer>(), null), Times.Once);

        // Act & Assert 3: QuickCreateByPhone blocks duplicate phone
        Assert.Throws<BusinessRuleException>(() => service.QuickCreateByPhone("0911222333", "Khách trùng"));
    }

    [Fact]
    public void CustomerService_UpdateCustomer_PreservesUnspecifiedFieldsAndUpdatesOrClearsAllergyNotes()
    {
        // Arrange
        var userContext = new Mock<ICurrentUserContext>();
        userContext.SetupGet(u => u.IsAuthenticated).Returns(true);
        userContext.SetupGet(u => u.UserId).Returns(1);
        userContext.SetupGet(u => u.Role).Returns(UserRole.Pharmacist);

        var dob = new DateTime(1990, 5, 15);
        var customer = new Customer(
            customerCode: "KH-PRESERVE",
            fullName: "Nguyễn Văn Cũ",
            phoneNumber: "0901112223",
            loyaltyPoints: 250,
            isActive: true,
            createdAt: new DateTime(2026, 1, 1),
            customerGroupId: 5,
            dateOfBirth: dob,
            gender: 1,
            address: "123 Lê Lợi, Q.1",
            citizenId: "079090001234",
            healthInsuranceNumber: "DN4790123456789",
            allergyNotes: "Dị ứng Penicillin",
            currentDebt: 150_000m,
            id: 42);

        var customerRepo = new Mock<ICustomerRepository>();
        customerRepo.Setup(r => r.GetById(42, null)).Returns(customer);

        var service = new CustomerService(customerRepo.Object, userContext.Object);

        // Act 1 — Cập nhật chỉ Họ tên, SĐT và Tiền sử dị ứng (các trường còn lại null)
        Customer updated = service.UpdateCustomer(
            customerId: 42,
            fullName: "Nguyễn Văn Mới",
            phoneNumber: "0909998887",
            allergyNotes: "  Dị ứng Aspirin  ");

        // Assert 1 — Giữ nguyên nhóm KH, CCCD, BHYT, địa chỉ, công nợ và không cần kiểm tra nhóm cũ
        Assert.Equal("Nguyễn Văn Mới", updated.FullName);
        Assert.Equal("0909998887", updated.PhoneNumber);
        Assert.Equal("Dị ứng Aspirin", updated.AllergyNotes);
        Assert.Equal(5, updated.CustomerGroupId);
        Assert.Equal(dob, updated.DateOfBirth);
        Assert.Equal((byte)1, updated.Gender);
        Assert.Equal("123 Lê Lợi, Q.1", updated.Address);
        Assert.Equal("079090001234", updated.CitizenId);
        Assert.Equal("DN4790123456789", updated.HealthInsuranceNumber);
        Assert.Equal(150_000m, updated.CurrentDebt);
        customerRepo.Verify(r => r.GetGroupById(It.IsAny<int>(), null), Times.Never);

        // Act 2 — Xóa trắng tiền sử dị ứng bằng chuỗi rỗng
        Customer cleared = service.UpdateCustomer(
            customerId: 42,
            fullName: "Nguyễn Văn Mới",
            phoneNumber: "0909998887",
            allergyNotes: "");

        // Assert 2 — AllergyNotes về null, các trường hành chính/công nợ vẫn được bảo toàn
        Assert.Null(cleared.AllergyNotes);
        Assert.Equal(5, cleared.CustomerGroupId);
        Assert.Equal("123 Lê Lợi, Q.1", cleared.Address);
        Assert.Equal("079090001234", cleared.CitizenId);
        Assert.Equal("DN4790123456789", cleared.HealthInsuranceNumber);
        Assert.Equal(150_000m, cleared.CurrentDebt);
        customerRepo.Verify(r => r.Update(customer, null), Times.Exactly(2));
    }

    private static Invoice CreateDraftInvoiceWithSubtotal(string code, decimal subtotal)
    {
        var saleDate = new DateTime(2026, 11, 20, 11, 0, 0);
        var invoice = new Invoice(code, saleDate, createdByUserId: 3);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 1, historicalUnitPrice: subtotal, historicalCostPrice: 0m, now: saleDate);
        return invoice;
    }
}
