using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace TroSinhVien.Application.Common.Behaviours;

/// <summary>Ghi log tên request và thời gian xử lý; cảnh báo khi chậm.</summary>
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var sw = Stopwatch.StartNew();
        var response = await next(cancellationToken);
        sw.Stop();

        if (sw.ElapsedMilliseconds > 500)
            _logger.LogWarning("Request chậm: {Request} mất {Elapsed} ms", name, sw.ElapsedMilliseconds);
        else
            _logger.LogInformation("Đã xử lý {Request} trong {Elapsed} ms", name, sw.ElapsedMilliseconds);

        return response;
    }
}

