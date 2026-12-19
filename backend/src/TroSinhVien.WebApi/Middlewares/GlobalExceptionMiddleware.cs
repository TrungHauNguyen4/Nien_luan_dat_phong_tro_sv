using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TroSinhVien.Application.Common.Exceptions;

namespace TroSinhVien.WebApi.Middlewares;

public class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        int? businessStatus = exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            BadRequestException => StatusCodes.Status400BadRequest,
            UnauthorizedException => StatusCodes.Status401Unauthorized,
            ForbiddenException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            BadGatewayException => StatusCodes.Status502BadGateway,
            _ => null
        };

        if (businessStatus is null && exception is DbUpdateException dbEx)
        {
            var (dbStatus, dbMsg) = MapDbUpdateException(dbEx);
            _logger.LogWarning(dbEx, "Lỗi ràng buộc dữ liệu {Status}: {Message}", dbStatus, dbMsg);
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = dbStatus;
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                ThanhCong = false,
                ThongBao = dbMsg
            }, JsonOptions));
            return;
        }

        context.Response.ContentType = "application/json";

        if (businessStatus is { } status)
        {
            _logger.LogWarning("Lỗi nghiệp vụ {Status}: {Message}", status, exception.Message);
            context.Response.StatusCode = status;

            // Giữ đúng hợp đồng API cũ mà frontend đang đọc: { thanhCong: false, thongBao: "..." }
            var body = new
            {
                ThanhCong = false,
                ThongBao = exception is ValidationException v
                    ? v.Errors.Values.SelectMany(e => e).FirstOrDefault() ?? exception.Message
                    : exception.Message,
                Errors = (exception as ValidationException)?.Errors
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
            return;
        }

        _logger.LogError(exception, "Đã xảy ra lỗi không mong muốn: {Message}", exception.Message);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Lỗi máy chủ nội bộ",
            Detail = _env.IsDevelopment() ? (exception.InnerException?.Message ?? exception.Message) : "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.",
            Instance = context.Request.Path
        };
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }

    private static (int StatusCode, string Message) MapDbUpdateException(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sqlEx)
        {
            return sqlEx.Number switch
            {
                2628 or 8152 => (StatusCodes.Status400BadRequest, "Dữ liệu nhập vào vượt quá độ dài tối đa cho phép."),
                515 => (StatusCodes.Status400BadRequest, "Thiếu trường thông tin bắt buộc."),
                547 => (StatusCodes.Status400BadRequest, "Dữ liệu tham chiếu không hợp lệ hoặc đang được sử dụng."),
                2601 or 2627 => (StatusCodes.Status409Conflict, "Dữ liệu bị trùng lặp với bản ghi đã tồn tại."),
                _ => (StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ theo ràng buộc cơ sở dữ liệu.")
            };
        }

        return (StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ theo ràng buộc cơ sở dữ liệu.");
    }
}
