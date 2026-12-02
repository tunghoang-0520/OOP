using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("promotions")]
[ApiController]
[Route("api/promotions")]
public sealed class PromotionsController : ControllerBase
{
    public sealed record CreatePromotionRequest(
        string PromotionCode,
        string ProgramName,
        PromotionDiscountType DiscountType,
        decimal DiscountValue,
        decimal? MaxDiscountAmount,
        decimal MinOrderAmount,
        DateTime StartDate,
        DateTime EndDate,
        string? Description,
        PromotionApplicableScope ApplicableScope = PromotionApplicableScope.All,
        int? TargetCategoryId = null,
        int? TargetDrugId = null,
        CustomerTier? MinMemberTier = null,
        int? UsageLimit = null);

    public sealed record UpdatePromotionRequest(
        string ProgramName,
        PromotionDiscountType DiscountType,
        decimal DiscountValue,
        decimal? MaxDiscountAmount,
        decimal MinOrderAmount,
        DateTime StartDate,
        DateTime EndDate,
        string? Description,
        PromotionApplicableScope ApplicableScope = PromotionApplicableScope.All,
        int? TargetCategoryId = null,
        int? TargetDrugId = null,
        CustomerTier? MinMemberTier = null,
        int? UsageLimit = null);

    public sealed record SetActiveRequest(bool IsActive);

    private readonly PromotionService _promotionService;

    public PromotionsController(PromotionService promotionService)
    {
        _promotionService = promotionService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<Promotion>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] bool? isActive = null)
    {
        return Ok(_promotionService.Search(keyword: keyword, isActive: isActive));
    }

    [HttpGet("effective")]
    public ActionResult<IReadOnlyList<Promotion>> GetEffective([FromQuery] DateTime? asOfDate = null)
    {
        return Ok(_promotionService.GetEffectivePromotions(asOfDate));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Promotion> GetById(int id)
    {
        Promotion? promo = _promotionService.GetById(id);
        return promo is null ? NotFound() : Ok(promo);
    }

    [HttpGet("by-code")]
    public ActionResult<Promotion> GetByCode([FromQuery] string code)
    {
        Promotion? promo = _promotionService.GetByCode(code);
        return promo is null ? NotFound() : Ok(promo);
    }

    [HttpPost]
    public ActionResult<Promotion> Create([FromBody] CreatePromotionRequest request)
    {
        Promotion created = _promotionService.CreatePromotion(
            request.PromotionCode,
            request.ProgramName,
            request.DiscountType,
            request.DiscountValue,
            request.MaxDiscountAmount,
            request.MinOrderAmount,
            request.StartDate,
            request.EndDate,
            request.Description,
            request.ApplicableScope,
            request.TargetCategoryId,
            request.TargetDrugId,
            request.MinMemberTier,
            request.UsageLimit);
        return Ok(created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Promotion> Update(int id, [FromBody] UpdatePromotionRequest request)
    {
        Promotion updated = _promotionService.UpdatePromotion(
            id,
            request.ProgramName,
            request.DiscountType,
            request.DiscountValue,
            request.MaxDiscountAmount,
            request.MinOrderAmount,
            request.StartDate,
            request.EndDate,
            request.Description,
            request.ApplicableScope,
            request.TargetCategoryId,
            request.TargetDrugId,
            request.MinMemberTier,
            request.UsageLimit);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/active")]
    public ActionResult<Promotion> SetActive(int id, [FromBody] SetActiveRequest request)
    {
        return Ok(_promotionService.SetPromotionActive(id, request.IsActive));
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        _promotionService.DeletePromotion(id);
        return NoContent();
    }
}
