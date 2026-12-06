using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/vietqr")]
public sealed class VietQrController : ControllerBase
{
    public sealed record VietQrSettingResponse(bool Configured, VietQrSetting? Setting);

    public sealed record SaveVietQrSettingRequest(
        string BankBin,
        string BankShortName,
        string AccountNumber,
        string AccountName,
        string? TransferPrefix);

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
        VietQrSetting? setting = _vietQrService.GetCurrentSetting();
        return Ok(new VietQrSettingResponse(setting is not null, setting));
    }

    [HttpPut("settings")]
    public ActionResult<VietQrSettingResponse> SaveSettings([FromBody] SaveVietQrSettingRequest request)
    {
        VietQrSetting saved = _vietQrService.SaveSetting(
            request.BankBin,
            request.BankShortName,
            request.AccountNumber,
            request.AccountName,
            request.TransferPrefix);
        return Ok(new VietQrSettingResponse(true, saved));
    }

    [HttpPost("generate")]
    public ActionResult<VietQrPayloadResult> GenerateDynamicQr([FromBody] GenerateVietQrRequest request)
    {
        VietQrPayloadResult result = _vietQrService.GenerateDynamicQr(request.InvoiceCode, request.Amount);
        return Ok(result);
    }
}
