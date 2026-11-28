using System.Text.Json;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.WebApi.Middleware;

/// <summary>
/// Global Exception Handler ánh xạ toàn bộ PharmacyDomainException sang JSON HTTP Status chuẩn (0 lộ stack trace).
/// </summary>
public sealed class DomainExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DomainExceptionMiddleware> _logger;

    public DomainExceptionMiddleware(RequestDelegate next, ILogger<DomainExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            await WriteErrorResponseAsync(context, ex);
        }
    }

    private async Task WriteErrorResponseAsync(HttpContext context, Exception ex)
    {
        int statusCode;
        string errorCode;
        string message = ex.Message;
        object? details = null;

        switch (ex)
        {
            case ValidationDomainException vEx:
                statusCode = StatusCodes.Status400BadRequest;
                errorCode = vEx.ErrorCode;
                break;

            case UnauthorizedAccessDomainException authEx:
                statusCode = StatusCodes.Status403Forbidden;
                errorCode = authEx.ErrorCode;
                details = new
                {
                    requiredRoles = authEx.RequiredRoles.Select(r => r.ToString()).ToArray(),
                    actualRole = authEx.ActualRole?.ToString()
                };
                break;

            case InsufficientStockException stockEx:
                statusCode = StatusCodes.Status409Conflict;
                errorCode = stockEx.ErrorCode;
                details = new
                {
                    drugId = stockEx.DrugId,
                    requestedQuantity = stockEx.RequestedQuantity,
                    availableQuantity = stockEx.AvailableQuantity
                };
                break;

            case AllergyConflictException allergyEx:
                statusCode = StatusCodes.Status409Conflict;
                errorCode = allergyEx.ErrorCode;
                details = new
                {
                    customerId = allergyEx.CustomerId,
                    activeIngredient = allergyEx.ActiveIngredient
                };
                break;

            case InvalidStateTransitionException stateEx:
                statusCode = StatusCodes.Status422UnprocessableEntity;
                errorCode = stateEx.ErrorCode;
                details = new
                {
                    currentState = stateEx.CurrentState,
                    targetState = stateEx.TargetState
                };
                break;

            case BusinessRuleException brEx:
                statusCode = StatusCodes.Status422UnprocessableEntity;
                errorCode = brEx.ErrorCode;
                break;

            case DataAccessException daEx:
                _logger.LogError(daEx, "Lỗi truy cập dữ liệu: {Message}", daEx.Message);
                statusCode = StatusCodes.Status500InternalServerError;
                errorCode = daEx.ErrorCode;
                break;

            default:
                _logger.LogError(ex, "Lỗi hệ thống không mong muốn: {Message}", ex.Message);
                statusCode = StatusCodes.Status500InternalServerError;
                errorCode = "INTERNAL_SERVER_ERROR";
                message = "Đã xảy ra lỗi hệ thống không mong muốn. Vui lòng thử lại hoặc liên hệ quản trị viên.";
                break;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        string payload = JsonSerializer.Serialize(new
        {
            errorCode,
            message,
            details
        });

        await context.Response.WriteAsync(payload);
    }
}
