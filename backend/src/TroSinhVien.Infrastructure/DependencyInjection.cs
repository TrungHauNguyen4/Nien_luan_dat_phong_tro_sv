using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Interfaces;
using TroSinhVien.Infrastructure.Persistence;
using TroSinhVien.Infrastructure.Persistence.Repositories;

namespace TroSinhVien.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=.\\SQLEXPRESS;Database=TroSinhVienDb;Trusted_Connection=True;TrustServerCertificate=True;";

        // Cấu hình EF Core với SQL Server và NetTopologySuite (xử lý tọa độ GPS / Spatial)
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.UseNetTopologySuite();
                sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
            });
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });

        // Đăng ký Interfaces
        services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IUnitOfWork>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        // Đăng ký Password Hasher & JWT Generator & Excel Service & Blockchain Service
        services.AddScoped<IPasswordHasher, Services.PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, Services.JwtTokenGenerator>();
        services.AddScoped<IExcelService, Services.ClosedXmlExcelService>();
        services.AddScoped<IBlockchainNotaryService, Services.BlockchainNotaryService>();
        services.AddScoped<INotificationService, Services.NotificationService>();

        return services;
    }
}
