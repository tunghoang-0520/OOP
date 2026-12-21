using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/vietqr")]
public sealed class VietQrController : ControllerBase
{
    public sealed record VietQrSettingResponse(bool Configured, VietQrAccountInfo? Setting);

    public sealed record GenerateVietQrRequest(
        string InvoiceCode,
        decimal Amount);

    private readonly VietQrService _vietQrService;

    public VietQrController(VietQrService vietQrService)
    {
        _vietQrService = vietQrService;
    }

    [HttpGet("settings")]
    public ActionResult<VietQrSettingResponse> GetSettings()
    {
        VietQrAccountInfo? setting = _vietQrService.GetCurrentSetting();
        return Ok(new VietQrSettingResponse(setting is not null, setting));
    }

    [HttpPost("generate")]
    public ActionResult<VietQrPayloadResult> GenerateDynamicQr([FromBody] GenerateVietQrRequest request)
    {
        VietQrPayloadResult result = _vietQrService.GenerateDynamicQr(request.InvoiceCode, request.Amount);
        return Ok(result);
    }
}
