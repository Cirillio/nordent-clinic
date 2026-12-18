using Microsoft.AspNetCore.Authentication;
using Nordent.Api.Authentication;
using Microsoft.EntityFrameworkCore;
using Nordent.Api.Data;
using Nordent.Api.Services;
using Nordent.Api.Health;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddDataProtection();
builder.Services.AddAuthentication("DevelopmentStaff")
    .AddScheme<AuthenticationSchemeOptions, DevelopmentStaffAuthenticationHandler>("DevelopmentStaff", _ => { });
builder.Services.AddAuthorizationBuilder().AddPolicy("Staff", policy => policy.RequireRole("Staff"));
builder.Services.AddHealthChecks()
    .AddCheck<SqlHealthCheck>("sql", timeout: TimeSpan.FromSeconds(3))
    .AddCheck<RedisHealthCheck>("redis", timeout: TimeSpan.FromSeconds(3));
builder.Services.AddScoped<ServiceCatalogService>();
builder.Services.AddScoped<DoctorCatalogService>();
builder.Services.AddScoped<RoomCatalogService>();
builder.Services.AddScoped<SlotAvailabilityService>();
builder.Services.AddScoped<ScheduleManagementService>();

// Получает подключение из конфигурации, чтобы окружения не зависели от секретов в коде.
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured.");
    }

    options.UseSqlServer(connectionString);
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(builder.Configuration["FrontendOrigin"] ?? "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    var options = ConfigurationOptions.Parse(redisConnection);
    options.AbortOnConnectFail = false;
    options.ConnectTimeout = 1000;
    options.ConnectRetry = 1;
    builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(options));
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();

app.MapGet("/api/ping", () => Results.Ok(new
{
    service = "nordent-api",
    status = "ok",
    timestamp = DateTimeOffset.UtcNow
}));

app.Run();
