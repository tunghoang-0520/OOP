using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Bộ định tuyến/tra cứu động các chiến lược giảm giá qua Constructor Injection (tuân thủ tuyệt đối OCP &amp; DIP).
/// Hỗ trợ các Concrete Strategy OCP (NoDiscount, MemberTier, BulkOrder và điểm Live OCP HolidayDiscountStrategy).
/// </summary>
public sealed class DiscountStrategyResolver
{
    private readonly Dictionary<string, IDiscountStrategy> _strategiesByCode;
    private readonly IReadOnlyList<IDiscountStrategy> _orderedStrategies;

    public DiscountStrategyResolver(IEnumerable<IDiscountStrategy> strategies)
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
    }

    public IReadOnlyList<IDiscountStrategy> GetAllStrategies() => _orderedStrategies;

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

        strategy = null;
        return false;
    }
}
