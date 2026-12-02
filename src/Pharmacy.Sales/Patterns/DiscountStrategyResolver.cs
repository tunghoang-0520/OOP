using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Bộ định tuyến/tra cứu động các chiến lược giảm giá qua Constructor Injection (tuân thủ tuyệt đối OCP &amp; DIP).
/// Hỗ trợ song song:
/// - Các Concrete Strategy OCP (NoDiscount, MemberTier, BulkOrder, NearExpiryClearance và điểm Live OCP HolidayDiscountStrategy).
/// - Các chương trình khuyến mãi động từ danh mục dbo.Promotion (BR14) qua CatalogPromotionDiscountStrategy.
/// </summary>
public sealed class DiscountStrategyResolver
{
    private readonly Dictionary<string, IDiscountStrategy> _strategiesByCode;
    private readonly IReadOnlyList<IDiscountStrategy> _orderedStrategies;
    private readonly IPromotionRepository? _promotionRepo;

    public DiscountStrategyResolver(
        IEnumerable<IDiscountStrategy> strategies,
        IPromotionRepository? promotionRepo = null)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        var lookup = new Dictionary<string, IDiscountStrategy>(StringComparer.OrdinalIgnoreCase);
        var ordered = new List<IDiscountStrategy>();

        foreach (IDiscountStrategy strategy in strategies)
        {
            if (strategy is null)
            {
                throw new ValidationDomainException("Danh sách chiến lược giảm giá không được chứa phần tử null.");
            }

            if (string.IsNullOrWhiteSpace(strategy.Code))
            {
                throw new ValidationDomainException(
                    $"Chiến lược giảm giá '{strategy.GetType().Name}' phải khai báo mã Code hợp lệ.");
            }

            string normalizedCode = strategy.Code.Trim();
            if (!lookup.TryAdd(normalizedCode, strategy))
            {
                throw new ValidationDomainException(
                    $"Mã chiến lược giảm giá '{normalizedCode}' bị đăng ký trùng lặp.");
            }

            ordered.Add(strategy);
        }

        if (ordered.Count == 0)
        {
            throw new ValidationDomainException("Phải đăng ký ít nhất một chiến lược giảm giá trong hệ thống.");
        }

        _strategiesByCode = lookup;
        _orderedStrategies = ordered.AsReadOnly();
        _promotionRepo = promotionRepo;
    }

    /// <summary>
    /// Trả về toàn bộ danh sách chiến lược OCP cốt lõi đã đăng ký theo thứ tự.
    /// </summary>
    public IReadOnlyList<IDiscountStrategy> GetAllStrategies()
    {
        return _orderedStrategies;
    }

    /// <summary>
    /// Trả về danh sách đầy đủ cho quầy POS: gồm các Strategy OCP cốt lõi + các CTKM đang hiệu lực từ danh mục dbo.Promotion (BR14).
    /// </summary>
    public IReadOnlyList<IDiscountStrategy> GetAllStrategiesWithCatalogPromotions(DateTime? asOfDate = null)
    {
        if (_promotionRepo is null)
        {
            return _orderedStrategies;
        }

        DateTime effectiveDay = (asOfDate ?? DateTime.Now).Date;
        IReadOnlyList<Promotion> activePromotions = _promotionRepo.Search(isActive: true, effectiveDate: effectiveDay);
        if (activePromotions.Count == 0)
        {
            return _orderedStrategies;
        }

        var combined = new List<IDiscountStrategy>(_orderedStrategies.Count + activePromotions.Count);
        combined.AddRange(_orderedStrategies);
        foreach (Promotion promo in activePromotions)
        {
            if (promo.IsEffectiveOn(effectiveDay) && promo.HasRemainingUsage())
            {
                combined.Add(new CatalogPromotionDiscountStrategy(promo));
            }
        }

        return combined.AsReadOnly();
    }

    /// <summary>
    /// Tra cứu chiến lược theo mã Code (ưu tiên Strategy OCP đã đăng ký, sau đó tra cứu danh mục Promotion nếu có).
    /// </summary>
    public IDiscountStrategy Resolve(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            if (_strategiesByCode.TryGetValue(NoDiscountStrategy.StrategyCode, out IDiscountStrategy? defaultStrategy))
            {
                return defaultStrategy;
            }

            return _orderedStrategies[0];
        }

        string normalizedCode = code.Trim();
        if (_strategiesByCode.TryGetValue(normalizedCode, out IDiscountStrategy? matched))
        {
            return matched;
        }

        if (TryResolvePromotionStrategy(normalizedCode, out IDiscountStrategy? promoStrategy))
        {
            return promoStrategy!;
        }

        throw new ValidationDomainException($"Không tìm thấy chiến lược giảm giá có mã '{normalizedCode}'.");
    }

    public bool TryResolve(string? code, out IDiscountStrategy? strategy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            strategy = null;
            return false;
        }

        string normalizedCode = code.Trim();
        if (_strategiesByCode.TryGetValue(normalizedCode, out strategy))
        {
            return true;
        }

        if (TryResolvePromotionStrategy(normalizedCode, out strategy))
        {
            return true;
        }

        strategy = null;
        return false;
    }

    private bool TryResolvePromotionStrategy(string normalizedCode, out IDiscountStrategy? strategy)
    {
        strategy = null;
        if (_promotionRepo is null)
        {
            return false;
        }

        if (MemberTierAndPromotionDiscountStrategy.HasPrefix(normalizedCode))
        {
            string promoCode = MemberTierAndPromotionDiscountStrategy.ExtractPromotionCode(normalizedCode);
            if (string.IsNullOrWhiteSpace(promoCode))
            {
                return false;
            }

            Promotion? promotion = _promotionRepo.GetByCode(promoCode);
            if (promotion is null)
            {
                return false;
            }

            IDiscountStrategy memberTierStrategy = _strategiesByCode.TryGetValue(
                MemberTierDiscountStrategy.StrategyCode,
                out IDiscountStrategy? registered)
                ? registered
                : new MemberTierDiscountStrategy();

            strategy = new MemberTierAndPromotionDiscountStrategy(memberTierStrategy, promotion);
            return true;
        }

        string singlePromoCode = CatalogPromotionDiscountStrategy.ExtractPromotionCode(normalizedCode);
        if (!string.IsNullOrWhiteSpace(singlePromoCode))
        {
            Promotion? promotion = _promotionRepo.GetByCode(singlePromoCode);
            if (promotion is not null)
            {
                strategy = new CatalogPromotionDiscountStrategy(promotion);
                return true;
            }
        }

        return false;
    }
}
