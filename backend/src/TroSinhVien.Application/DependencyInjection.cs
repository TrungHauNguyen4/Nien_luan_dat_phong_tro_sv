using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TroSinhVien.Application.Common.Behaviours;

namespace TroSinhVien.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Đăng ký MediatR cho toàn bộ Handlers trong tầng Application + pipeline behaviours
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        // Đăng ký FluentValidation
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
