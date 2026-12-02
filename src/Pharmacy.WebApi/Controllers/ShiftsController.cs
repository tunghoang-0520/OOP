using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("shifts")]
[ApiController]
[Route("api/shifts")]
public sealed class ShiftsController : ControllerBase
{
    public sealed record CurrentWorkShiftResponse(bool HasOpenShift, WorkShiftDetailDto? Shift);

    private readonly WorkShiftService _shiftService;

    public ShiftsController(WorkShiftService shiftService)
    {
        _shiftService = shiftService;
    }

    [HttpGet("current")]
    public ActionResult<CurrentWorkShiftResponse> GetCurrentOpenShift()
    {
        WorkShiftDetailDto? current = _shiftService.GetCurrentOpenShift();
        return Ok(new CurrentWorkShiftResponse(current is not null, current));
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<WorkShiftDetailDto>> Search(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] WorkShiftStatus? status = null,
        [FromQuery] string? keyword = null)
    {
        return Ok(_shiftService.Search(fromDate, toDate, status, keyword));
    }

    [HttpGet("{id:int}")]
    public ActionResult<WorkShiftDetailDto> GetById(int id)
    {
        WorkShiftDetailDto? shift = _shiftService.GetById(id);
        return shift is null ? NotFound() : Ok(shift);
    }

    [HttpPost("open")]
    public ActionResult<WorkShiftDetailDto> OpenShift([FromBody] OpenWorkShiftRequest request)
    {
        WorkShiftDetailDto opened = _shiftService.OpenShift(request);
        return CreatedAtAction(nameof(GetById), new { id = opened.Id }, opened);
    }

    [HttpPost("{id:int}/close")]
    public ActionResult<WorkShiftDetailDto> CloseShift(int id, [FromBody] CloseWorkShiftRequest request)
    {
        return Ok(_shiftService.CloseShift(id, request));
    }

    [HttpPost("{id:int}/cash-flows")]
    public ActionResult<WorkShiftCashFlowDto> RecordCashFlow(int id, [FromBody] RecordCashFlowRequest request)
    {
        return Ok(_shiftService.RecordCashFlow(id, request));
    }
}
