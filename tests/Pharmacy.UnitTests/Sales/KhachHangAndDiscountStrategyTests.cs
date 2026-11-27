using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Bộ Unit Tests AAA cho KhachHang (UT17: BR07 dị ứng &amp; BR10 biên thăng hạng 99→100)
/// và GoF Strategy IDiscountStrategy + DiscountStrategyResolver (UT18: độ chính xác decimal &amp; biên 999,999 vs 1,000,000).
/// </summary>
public sealed class KhachHangAndDiscountStrategyTests
{
    [Fact]
    public void UT17_KhachHang_PointsTierBoundariesAndAllergyConflict_EnforcesBR07AndBR10()
    {
        // Arrange — Khách hàng ở đúng biên dưới 99 điểm (Standard) kèm tiền sử dị ứng Penicillin, Aspirin
        var customer = new KhachHang(
            customerCode: "KH-UT17",
            fullName: "Phạm Hoàng Dũng",
            phoneNumber: "0912345678",
            allergyHistory: "Penicillin, Aspirin",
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

        // Act & Assert 5 — BR07 kiểm tra dị ứng hoạt chất không phân biệt hoa thường
        Assert.True(customer.HasAllergyConflict("Amoxicillin (PENICILLIN) + Clavulanic Acid"));
        Assert.True(customer.HasAllergyConflict("aspirin 500mg"));
        Assert.False(customer.HasAllergyConflict("Paracetamol 500mg"));

        AllergyConflictException allergyEx = Assert.Throws<AllergyConflictException>(() =>
            customer.EnsureNoAllergyConflict("Aspirin pH8 500mg"));
        Assert.Equal(4, allergyEx.CustomerId);
        Assert.Equal("Aspirin pH8 500mg", allergyEx.ActiveIngredient);
    }

    [Fact]
    public void UT18_DiscountStrategies_CalculateExactDecimalAmountsAndBoundaries()
    {
        // Arrange
        var noDiscount = new NoDiscountStrategy();
        var memberTier = new MemberTierDiscountStrategy();
        var bulkOrder = new BulkOrderDiscountStrategy();
        var resolver = new DiscountStrategyResolver([noDiscount, memberTier, bulkOrder]);

        var standardCustomer = new KhachHang("KH-STD", "KH Standard", loyaltyPoints: 50);
        var silverCustomer = new KhachHang("KH-SLV", "KH Silver", loyaltyPoints: 100);
        var goldCustomer = new KhachHang("KH-GLD", "KH Gold", loyaltyPoints: 500);
        var vipCustomer = new KhachHang("KH-VIP", "KH VIP", loyaltyPoints: 1000);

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

    private static HoaDon CreateDraftInvoiceWithSubtotal(string code, decimal subtotal)
    {
        var saleDate = new DateTime(2026, 11, 20, 11, 0, 0);
        var invoice = new HoaDon(code, saleDate, createdByUserId: 3);
        invoice.AddLineItem(drugId: 1, batchId: 1, quantity: 1, historicalUnitPrice: subtotal, historicalCostPrice: 0m, now: saleDate);
        return invoice;
    }
}
