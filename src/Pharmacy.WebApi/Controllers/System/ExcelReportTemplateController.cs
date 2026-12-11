using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Middleware;
using Pharmacy.WebApi.Services;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/reports/excel-template")]
[RbacFeature("system-settings")]
public sealed class ExcelReportTemplateController : ControllerBase
{
    private const long MaxUploadBytes = 5 * 1024 * 1024;
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IExcelReportTemplateProvider _templateProvider;
    private readonly ReportExporterFactory _exporterFactory;
    private readonly ICurrentUserContext _userContext;
    private readonly IAuditLogService _auditLogService;

    public ExcelReportTemplateController(
        IExcelReportTemplateProvider templateProvider,
        ReportExporterFactory exporterFactory,
        ICurrentUserContext userContext,
        IAuditLogService auditLogService)
    {
        _templateProvider = templateProvider;
        _exporterFactory = exporterFactory;
        _userContext = userContext;
        _auditLogService = auditLogService;
    }

    [HttpGet]
    public ActionResult<ExcelTemplateInfoDto> GetInfo()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        return Ok(_templateProvider.GetTemplateInfo());
    }

    [HttpGet("download")]
    public IActionResult DownloadTemplate()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        byte[] bytes = _templateProvider.GetCurrentTemplateBytes(out string fileName);
        return File(bytes, ExcelContentType, fileName);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<ActionResult<ExcelTemplateInfoDto>> UploadTemplate(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (file is null || file.Length == 0)
        {
            throw new ValidationDomainException("Vui lòng chọn tệp khung mẫu Excel (.xlsx) để tải lên.");
        }

        if (file.Length > MaxUploadBytes)
        {
            throw new ValidationDomainException("Kích thước tệp khung mẫu Excel không được vượt quá 5 MB.");
        }

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, cancellationToken);
        string actorName = _userContext.FullName ?? _userContext.Username ?? "Admin";

        ExcelTemplateInfoDto info = _templateProvider.SaveUploadedTemplate(ms.ToArray(), file.FileName, actorName);
        _auditLogService.Record(
            "EXCEL_TEMPLATE_UPLOADED",
            "INFO",
            $"Admin tải lên khung mẫu báo cáo Excel mới: {info.FileName} ({info.FileSizeBytes} bytes).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return Ok(info);
    }

    [HttpPut("builder-config")]
    public ActionResult<ExcelTemplateInfoDto> SaveBuilderConfig([FromBody] ExcelTemplateBuilderConfigDto config)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        ArgumentNullException.ThrowIfNull(config);

        string actorName = _userContext.FullName ?? _userContext.Username ?? "Admin";
        ExcelTemplateInfoDto info = _templateProvider.SaveBuilderConfig(config, actorName);

        _auditLogService.Record(
            "EXCEL_TEMPLATE_CONFIG_UPDATED",
            "INFO",
            $"Admin cập nhật cấu hình khung mẫu báo cáo Excel (Sheet: {info.BuilderConfig.SheetName}, Màu: {info.BuilderConfig.PrimaryColorHex}).",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return Ok(info);
    }

    [HttpPost("reset")]
    public ActionResult<ExcelTemplateInfoDto> ResetToDefault()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);
        string actorName = _userContext.FullName ?? _userContext.Username ?? "Admin";

        ExcelTemplateInfoDto info = _templateProvider.ResetToDefault(actorName);
        _auditLogService.Record(
            "EXCEL_TEMPLATE_RESET",
            "INFO",
            "Admin khôi phục khung mẫu báo cáo Excel về mặc định.",
            actorUserId: actorUserId,
            actorUsername: _userContext.Username);

        return Ok(info);
    }

    [HttpGet("preview-export")]
    public IActionResult PreviewExport()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        string generatedBy = _userContext.FullName ?? _userContext.Username ?? "Admin";

        var sampleRequest = new ReportExportRequest(
            ReportTitle: "BÁO CÁO MẪU KIỂM TRA KHUNG EXCEL",
            Subtitle: $"Dữ liệu minh họa kiểm tra bố cục khung xuất | Ngày {DateTime.Today:dd/MM/yyyy}",
            GeneratedAt: DateTime.Now,
            GeneratedBy: generatedBy,
            Headers: ["Mã thuốc", "Tên thuốc", "ĐVT", "Số lượng tồn", "Giá trị tồn (VNĐ)"],
            Rows:
            [
                ["TH001", "Paracetamol 500mg", "Hộp", "120", "7,800,000"],
                ["TH002", "Amoxicillin 500mg", "Hộp", "85", "6,375,000"],
                ["TH003", "Vitamin C 1000mg sủi", "Tuýp", "60", "3,300,000"]
            ],
            SummaryTotals: new Dictionary<string, string>
            {
                ["Tổng số mặt hàng mẫu"] = "3",
                ["Tổng giá trị tồn minh họa"] = "17,475,000 đ"
            });

        (byte[] bytes, string contentType, string fileName) = ReportExportStreamHelper.ExportToBytes(
            _exporterFactory,
            "EXCEL",
            sampleRequest,
            "XemTruoc_KhungBaoCao");

        return File(bytes, contentType, fileName);
    }
}
