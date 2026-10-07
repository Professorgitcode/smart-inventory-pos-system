using backend.Infrastructure.Persistence;
using backend.Infrastructure.Persistence.Seeding;
using backend.Infrastructure.Persistence.Repositories;
using backend.Infrastructure.Persistence.Repositories.Auth;
using backend.Infrastructure.Payments;
using backend.Infrastructure.Time;
using backend.Infrastructure.Payments.Gateways;
using backend.Infrastructure.ExternalServices.ExchangeRates;
using backend.Domain.Entities;
using backend.Services;
using backend.Middleware;
using backend.Application.Suppliers.Abstractions;
using backend.Application.Orders.Abstractions;
using backend.Application.Products.Abstractions;
using backend.Application.Auth.Abstractions;
using backend.Application.Payments.Abstractions;
using backend.Application.Payments.Configuration;
using backend.Application.Common.Abstractions;
using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Services;
using QuestPDF.Infrastructure;
using backend.Services.Auth;
using Microsoft.AspNetCore.Identity;
using backend.Services.Reports;
using backend.Services.Reports.Exports.Csv;
using backend.Services.Reports.Exports.Docx;
using backend.Services.Reports.Exports.Excel;
using backend.Services.Reports.Exports.Pdf;
using Microsoft.EntityFrameworkCore;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ====================================
// JWT AUTHENTICATION CONFIGURATION
// ====================================

var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "JWT signing key is not configured."
    );
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
// ====================================
// PAYNOW CONFIGURATION
// ====================================

builder.Services.Configure<PaynowOptions>(
    builder.Configuration.GetSection("Paynow")
);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            ),

            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateLifetime = true,

            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// ====================================
// AUTHORIZATION
// ====================================

builder.Services.AddAuthorization();

QuestPDF.Settings.License = LicenseType.Community;
builder.Services.AddOpenApi();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICurrencyRepository, CurrencyRepository>();
builder.Services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
builder.Services.AddScoped<IExchangeRateService, ExchangeRateService>();
builder.Services.AddScoped<IExchangeRateSyncService, ExchangeRateSyncService>();
builder.Services.AddScoped<IExchangeRateResolutionService, ExchangeRateResolutionService>();
builder.Services.Configure<ExchangeRateOptions>(
    builder.Configuration.GetSection("ExchangeRate"));
builder.Services.Configure<ZimRateOptions>(
    builder.Configuration.GetSection("ZimRate"));
builder.Services.AddHttpClient<IExchangeRateProvider,ZimRateExchangeRateProvider>();
builder.Services.AddScoped<PasswordHasher<User>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<SupplierIntelligenceService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IPaymentGateway, CashGateway>();
builder.Services.AddScoped<IPaymentGateway, PaynowGateway>();
builder.Services.AddScoped<IPaymentGatewayResolver,PaymentGatewayResolver>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<SalesReportPdfExporter>();
builder.Services.AddScoped<SalesReportExcelExporter>();
builder.Services.AddScoped<SalesReportCsvExporter>();
builder.Services.AddScoped<SalesReportDocxExporter>();
builder.Services.AddScoped<InventoryInsightService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ForecastService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ProductForecastService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=inventory.db"));
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact",
        policy =>
        {
            policy.WithOrigins("http://localhost:3000")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();



// ====================================
// DEVELOPMENT USER SEEDING
// ====================================

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var services = scope.ServiceProvider;

    var context =
        services.GetRequiredService<AppDbContext>();

    var passwordHasher =
        services.GetRequiredService<PasswordHasher<User>>();

    await AuthSeeder.SeedAsync(
        context,
        passwordHasher,
        builder.Configuration
    );

    await CurrencySeeder.SeedAsync(context);

    app.MapOpenApi();
}

app.UseMiddleware<ExceptionMiddleware>();

app.UseCors("AllowReact");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
