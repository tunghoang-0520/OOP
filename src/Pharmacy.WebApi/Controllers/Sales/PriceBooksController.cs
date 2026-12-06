using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/price-books")]
public sealed class PriceBooksController : ControllerBase
{
    public sealed record PriceBookItemRequest(
        int DrugId,
        decimal CustomPrice);

    public sealed record CreatePriceBookRequest(
        string PriceBookCode,
        string PriceBookName,
        int? CustomerGroupId,
        CustomerTier? MinMemberTier,
        DateTime? StartDate,
        DateTime? EndDate,
        bool IsDefault,
        string? Description,
        IReadOnlyList<PriceBookItemRequest> Items);

    public sealed record UpdatePriceBookRequest(
        string PriceBookName,
        int? CustomerGroupId,
        CustomerTier? MinMemberTier,
        DateTime? StartDate,
        DateTime? EndDate,
        bool IsDefault,
        string? Description,
        IReadOnlyList<PriceBookItemRequest> Items);

    public sealed record SetActiveRequest(bool IsActive);

    private readonly PriceBookService _priceBookService;

    public PriceBooksController(PriceBookService priceBookService)
    {
        _priceBookService = priceBookService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PriceBook>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false)
    {
        bool? isActiveFilter = includeInactive ? null : true;
        return Ok(_priceBookService.Search(keyword: keyword, isActive: isActiveFilter));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PriceBook> GetById(int id)
    {
        PriceBook? priceBook = _priceBookService.GetById(id);
        return priceBook is null ? NotFound() : Ok(priceBook);
    }

    [HttpGet("{id:int}/resolve-prices")]
    public ActionResult<Dictionary<int, decimal>> ResolveDrugPrices(int id)
    {
        return Ok(_priceBookService.ResolveDrugPrices(id));
    }

    [HttpPost]
    public ActionResult<PriceBook> Create([FromBody] CreatePriceBookRequest request)
    {
        IEnumerable<PriceBookService.PriceBookItemInput> items = (request.Items ?? Array.Empty<PriceBookItemRequest>())
            .Select(item => new PriceBookService.PriceBookItemInput(item.DrugId, item.CustomPrice));

        PriceBook created = _priceBookService.Create(
            request.PriceBookCode,
            request.PriceBookName,
            request.CustomerGroupId,
            request.MinMemberTier,
            request.StartDate,
            request.EndDate,
            request.IsDefault,
            request.Description,
            items);

        return Ok(created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<PriceBook> Update(int id, [FromBody] UpdatePriceBookRequest request)
    {
        IEnumerable<PriceBookService.PriceBookItemInput> items = (request.Items ?? Array.Empty<PriceBookItemRequest>())
            .Select(item => new PriceBookService.PriceBookItemInput(item.DrugId, item.CustomPrice));

        PriceBook updated = _priceBookService.Update(
            id,
            request.PriceBookName,
            request.CustomerGroupId,
            request.MinMemberTier,
            request.StartDate,
            request.EndDate,
            request.IsDefault,
            request.Description,
            items);

        return Ok(updated);
    }

    [HttpPatch("{id:int}/active")]
    public ActionResult<PriceBook> SetActive(int id, [FromBody] SetActiveRequest request)
    {
        return Ok(_priceBookService.SetActive(id, request.IsActive));
    }
}
