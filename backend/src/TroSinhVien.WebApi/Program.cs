using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TroSinhVien.Application;
using TroSinhVien.Infrastructure;
using TroSinhVien.Infrastructure.Persistence;
using TroSinhVien.WebApi.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký các dịch vụ theo từng tầng Clean Architecture
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TroSinhVien.Application.Common.Interfaces.ICurrentUserService, TroSinhVien.WebApi.Services.CurrentUserService>();
builder.Services.AddScoped<TroSinhVien.Application.Common.Interfaces.IFileStorageService, TroSinhVien.WebApi.Services.LocalFileStorageService>();
builder.Services.AddScoped<TroSinhVien.Application.Common.Interfaces.IRealtimeNotificationPublisher, TroSinhVien.WebApi.Services.SignalRNotificationPublisher>();
builder.Services.AddSignalR();

// 2. Đăng ký Controllers & JSON options
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// 3. Cấu hình Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Trọ Sinh Viên API - Clean Architecture",
        Version = "v1",
        Description = "Hệ thống API RESTful tìm kiếm, so sánh và quản lý phòng trọ sinh viên"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập token JWT của bạn (Swagger tự động gửi tiền tố 'Bearer ')."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// 4. Cấu hình JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"];
if (string.IsNullOrWhiteSpace(secretKey))
{
    throw new InvalidOperationException("Chưa cấu hình JwtSettings:SecretKey (vui lòng thiết lập qua dotnet user-secrets hoặc biến môi trường).");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"] ?? "TroSinhVienApi",
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"] ?? "TroSinhVienClient",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
                return Task.CompletedTask;
            }

            var authHeader = context.Request.Headers.Authorization.ToString();
            if (!string.IsNullOrEmpty(authHeader))
            {
                if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    context.Token = authHeader.Substring("Bearer ".Length).Trim();
                }
                else
                {
                    // Tự động nhận diện nếu người dùng chỉ dán mỗi chuỗi token không có chữ Bearer
                    context.Token = authHeader.Trim();
                }
            }
            return Task.CompletedTask;
        },
        OnTokenValidated = async context =>
        {
            var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userId))
            {
                context.Fail("Token không chứa định danh người dùng hợp lệ.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var activeUser = await db.NguoiDungs
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.IsDeleted, u.TrangThaiHoatDong, u.TrangThaiTaiKhoan })
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

            if (activeUser == null || activeUser.IsDeleted || !activeUser.TrangThaiHoatDong || activeUser.TrangThaiTaiKhoan == 3)
            {
                context.Fail("Tài khoản đã bị khóa hoặc xóa khỏi hệ thống.");
            }
        }
    };
});

// 5. Cấu hình CORS theo danh sách origin cho phép (hỗ trợ SignalR credentials)
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:3000", "http://127.0.0.1:3000" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// 5b. Giới hạn tần suất gọi API (Rate Limiting) cho các endpoint xác thực
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// 6. Chỉ tự động áp dụng Migration ở môi trường Development (không tự SeedData vào DB thật)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await context.Database.MigrateAsync();
}

// 7. Cấu hình HTTP request pipeline
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Trọ Sinh Viên API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors("AllowAll");
app.UseRateLimiter();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<TroSinhVien.WebApi.Hubs.NotificationHub>("/hubs/notifications");

// Health check endpoint
app.MapGet("/api/health", () => Results.Ok(new
{
    Status = "Healthy",
    Architecture = "Clean Architecture (.NET 9 + SQL Server)",
    Project = "Trọ Sinh Viên Platform",
    Timestamp = DateTime.UtcNow
}));

app.Run();
