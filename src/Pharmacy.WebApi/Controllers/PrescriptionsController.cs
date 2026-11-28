using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/prescriptions")]
public sealed class PrescriptionsController : ControllerBase
{
    public sealed record CreatePrescriptionRequest(
        string PrescriptionCode,
        int CustomerId,
        string PrescribingDoctor,
        string MedicalFacility,
        string Diagnosis,
        DateTime PrescriptionDate,
        IReadOnlyList<PrescriptionItemInput> Items,
        string? Notes);

    public sealed record UpdatePrescriptionRequest(
        string PrescribingDoctor,
        string MedicalFacility,
        string Diagnosis,
        DateTime PrescriptionDate,
        IReadOnlyList<PrescriptionItemInput> Items,
        string? Notes);

    public sealed record CancelPrescriptionRequest(string Reason);
    public sealed record MarkExpiredRequest(DateTime? AsOfDate);

    private readonly PrescriptionService _prescriptionService;

    public PrescriptionsController(PrescriptionService prescriptionService)
    {
        _prescriptionService = prescriptionService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<Prescription>> Search(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? customerId = null,
        [FromQuery] PrescriptionStatus? status = null,
        [FromQuery] string? keyword = null)
    {
        return Ok(_prescriptionService.Search(fromDate, toDate, customerId, status, keyword));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Prescription> GetById(int id)
    {
        Prescription? rx = _prescriptionService.GetById(id);
        return rx is null ? NotFound() : Ok(rx);
    }

    [HttpGet("valid-pending")]
    public ActionResult<IReadOnlyList<Prescription>> GetValidPending(
        [FromQuery] int customerId,
        [FromQuery] DateTime? asOfDate = null)
    {
        return Ok(_prescriptionService.GetValidPendingForCustomer(customerId, asOfDate));
    }

    [HttpPost]
    public ActionResult<Prescription> Create([FromBody] CreatePrescriptionRequest request)
    {
        Prescription created = _prescriptionService.CreatePrescription(
            prescriptionCode: request.PrescriptionCode,
            customerId: request.CustomerId,
            prescribingDoctor: request.PrescribingDoctor,
            medicalFacility: request.MedicalFacility,
            diagnosis: request.Diagnosis,
            prescriptionDate: request.PrescriptionDate,
            items: request.Items,
            notes: request.Notes,
            documentDate: DateTime.Now);
        return Ok(created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Prescription> Update(int id, [FromBody] UpdatePrescriptionRequest request)
    {
        Prescription updated = _prescriptionService.UpdatePrescription(
            prescriptionId: id,
            prescribingDoctor: request.PrescribingDoctor,
            medicalFacility: request.MedicalFacility,
            diagnosis: request.Diagnosis,
            prescriptionDate: request.PrescriptionDate,
            items: request.Items,
            notes: request.Notes,
            updatedAt: DateTime.Now);
        return Ok(updated);
    }

    [HttpPost("{id:int}/cancel")]
    public ActionResult<Prescription> Cancel(int id, [FromBody] CancelPrescriptionRequest request)
    {
        return Ok(_prescriptionService.CancelPrescription(id, request.Reason));
    }

    [HttpPost("{id:int}/mark-expired")]
    public ActionResult<Prescription> MarkExpired(int id, [FromBody] MarkExpiredRequest? request)
    {
        return Ok(_prescriptionService.MarkExpiredIfOverdue(id, request?.AsOfDate));
    }
}
