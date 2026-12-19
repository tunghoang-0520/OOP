using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Shared.Contracts;
using Pharmacy.WebApi.Middleware;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[RbacFeature("permissions")]
[ApiController]
[Route("api/rbac-matrix")]
public sealed class RbacMatrixController : ControllerBase
{
    private readonly RbacMatrixService _rbacMatrixService;

    public RbacMatrixController(RbacMatrixService rbacMatrixService)
    {
        _rbacMatrixService = rbacMatrixService;
    }

    [HttpGet]
    public ActionResult<RbacMatrixSnapshotDto> GetMatrix()
    {
        return Ok(_rbacMatrixService.GetMatrix());
    }

    [HttpPut]
    public ActionResult<RbacMatrixSnapshotDto> UpdateMatrix([FromBody] UpdateRbacMatrixRequest request)
    {
        return Ok(_rbacMatrixService.UpdateMatrix(request));
    }

    [HttpPost("reset")]
    public ActionResult<RbacMatrixSnapshotDto> ResetToDefaults()
    {
        return Ok(_rbacMatrixService.ResetToDefaults());
    }
}
