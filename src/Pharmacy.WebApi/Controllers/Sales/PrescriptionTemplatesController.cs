using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/prescription-templates")]
public sealed class PrescriptionTemplatesController : ControllerBase
{
    public sealed record TemplateItemRequest(
        int DrugId,
        int Quantity,
        string DosageInstruction);

    public sealed record CreateTemplateRequest(
        string TemplateCode,
        string TemplateName,
        string? Diagnosis,
        string? Notes,
        IReadOnlyList<TemplateItemRequest> Items);

    public sealed record UpdateTemplateRequest(
        string TemplateName,
        string? Diagnosis,
        string? Notes,
        IReadOnlyList<TemplateItemRequest> Items);

    public sealed record SetActiveRequest(bool IsActive);

    private readonly PrescriptionTemplateService _templateService;

    public PrescriptionTemplatesController(PrescriptionTemplateService templateService)
    {
        _templateService = templateService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<PrescriptionTemplate>> Search(
        [FromQuery] string? keyword = null,
        [FromQuery] bool includeInactive = false)
    {
        bool? isActiveFilter = includeInactive ? null : true;
        return Ok(_templateService.Search(keyword: keyword, isActive: isActiveFilter));
    }

    [HttpGet("{id:int}")]
    public ActionResult<PrescriptionTemplate> GetById(int id)
    {
        PrescriptionTemplate? template = _templateService.GetById(id);
        return template is null ? NotFound() : Ok(template);
    }

    [HttpPost]
    public ActionResult<PrescriptionTemplate> Create([FromBody] CreateTemplateRequest request)
    {
        IEnumerable<PrescriptionTemplateService.TemplateItemInput> items = (request.Items ?? Array.Empty<TemplateItemRequest>())
            .Select(item => new PrescriptionTemplateService.TemplateItemInput(
                item.DrugId,
                item.Quantity,
                item.DosageInstruction));

        PrescriptionTemplate created = _templateService.Create(
            request.TemplateCode,
            request.TemplateName,
            request.Diagnosis,
            request.Notes,
            items);

        return Ok(created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<PrescriptionTemplate> Update(int id, [FromBody] UpdateTemplateRequest request)
    {
        IEnumerable<PrescriptionTemplateService.TemplateItemInput> items = (request.Items ?? Array.Empty<TemplateItemRequest>())
            .Select(item => new PrescriptionTemplateService.TemplateItemInput(
                item.DrugId,
                item.Quantity,
                item.DosageInstruction));

        PrescriptionTemplate updated = _templateService.Update(
            id,
            request.TemplateName,
            request.Diagnosis,
            request.Notes,
            items);

        return Ok(updated);
    }

    [HttpPatch("{id:int}/active")]
    public ActionResult<PrescriptionTemplate> SetActive(int id, [FromBody] SetActiveRequest request)
    {
        return Ok(_templateService.SetActive(id, request.IsActive));
    }
}
