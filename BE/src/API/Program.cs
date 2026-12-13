using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using OnePortal.API.Middlewares;
using OnePortal.Application.Abstractions;
using OnePortal.Application.DependencyInjection.Extensions;
using OnePortal.Infrastructure.Authentication;
using OnePortal.Infrastructure.DependencyInjection.Extensions;
using OnePortal.Persistence;
using OnePortal.Persistence.Data;
using OnePortal.Persistence.DependencyInjection.Extensions;
using OnePortal.Persistence.Initialization;
using OnePortal.Presentation.APIs.PhotoPrint;
using OnePortal.Presentation.APIs.Travel;
using OnePortal.Presentation.APIs.Restaurant;
using OnePortal.Presentation.APIs.Hrm;
using OnePortal.Presentation.APIs.Reelmark;
using OnePortal.Presentation.Authorization;
using OnePortal.Presentation.DependencyInjection.Extensions;

var initializeDatabase = args.Contains("--initialize-database", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(argument => argument != "--initialize-database").ToArray());

if (initializeDatabase)
{
    var migrationConnection = Environment.GetEnvironmentVariable("TEMPLATE_MIGRATION_CONNECTION_STRING")
        ?? builder.Configuration.GetConnectionString("MigrationConnection") ?? builder.Configuration.GetConnectionString("DefaultConnection");
    builder.Configuration["ConnectionStrings:DefaultConnection"] = migrationConnection;
    builder.Services.AddPersistence(builder.Configuration);
    await using var initializationApp = builder.Build();
    await using var scope = initializationApp.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var tenantKey = builder.Configuration["TenantInitialization:TenantKey"];
    var appKey = builder.Configuration["TenantInitialization:AppKey"];
    if (tenantKey is not null || appKey is not null)
    {
        if (string.IsNullOrWhiteSpace(tenantKey) || string.IsNullOrWhiteSpace(appKey))
            throw new InvalidOperationException("Supply both TenantInitialization:TenantKey and TenantInitialization:AppKey.");
        await DatabaseInitializer.InitializeTenantApplicationAsync(database, tenantKey, appKey);
        return;
    }

    await DatabaseInitializer.InitializeAsync(database);
    await DatabaseInitializer.BootstrapAdministratorAsync(database, builder.Configuration);
    return;
}

// Add Services
builder.Services.AddDataProtection();
builder.Services.AddSingleton<IPhotoUploadPreview, OnePortal.API.PhotoUploadPreview>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "OnePortal API",
        Version = "v1",
        Description = "Shared portal API for tenants, templates and quoting"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token theo dạng: Bearer {token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

// Configure CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173", "http://localhost:5174", "http://localhost:5175", "http://localhost:5176", "http://localhost:5177", "http://localhost:5178", "http://localhost:5179", "http://localhost:5180", "http://localhost:5181", "http://localhost:3000", "http://127.0.0.1:5181" };
var additionalOrigins = builder.Configuration.GetSection("Cors:AdditionalOrigins").Get<string[]>() ?? [];

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        options.KnownProxies.Add(IPAddress.Parse(proxy));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins.Union(additionalOrigins).ToArray())
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Configure Authentication & JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
    if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(jwtSettings.PrivateKeyPem))
        throw new InvalidOperationException("Production requires Jwt:PrivateKeyPem and RSA signing.");
    var validationKey = JwtKeyMaterial.Create(jwtSettings, signing: false);
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer, ValidAudience = jwtSettings.Audience, IssuerSigningKey = validationKey,
        ValidAlgorithms = validationKey is RsaSecurityKey ? [SecurityAlgorithms.RsaSha256] : [SecurityAlgorithms.HmacSha256]
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PlatformAdmin", policy => policy.RequireAuthenticatedUser().RequireClaim("platform_admin", "true"));
    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
        policy.RequireAuthenticatedUser().RequireRole("Admin"));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter(PhotoUploadApi.UploadRatePolicy, limiter =>
    {
        limiter.PermitLimit = builder.Configuration.GetValue("PhotoPrint:UploadsPerMinute", 180);
        limiter.Window = TimeSpan.FromMinutes(1);
    });
    options.AddPolicy(PhotoPaymentsApi.ConfirmRatePolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        (context.Connection.RemoteIpAddress?.ToString(), (context.Items[TenantRoutingMiddleware.SelectionKey] as ValueTuple<string, string>?)?.Item1),
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("PhotoPrint:PaymentConfirmationsPerMinute", 180),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
    options.AddPolicy(TravelBookingApi.WriteRatePolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        (context.Connection.RemoteIpAddress?.ToString(), (context.Items[TenantRoutingMiddleware.SelectionKey] as ValueTuple<string, string>?)?.Item1),
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("Travel:GuestRequestsPerMinute", 60),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
    foreach (var (policy, permitLimit) in new[] { (RestaurantGuestApi.WriteRatePolicy, 25), (ReelmarkApi.ContactRatePolicy, 10), ("virtualfit-payment", 20), ("virtualfit-checkout", 20), ("virtualfit-track", 30), ("guestbook-write", 15) })
        options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            (context.Connection.RemoteIpAddress?.ToString(), (context.Items[TenantRoutingMiddleware.SelectionKey] as ValueTuple<string, string>?)?.Item1),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy(HrmRecruitmentApi.CareersRatePolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        (context.Connection.RemoteIpAddress?.ToString(), (context.Items[TenantRoutingMiddleware.SelectionKey] as ValueTuple<string, string>?)?.Item1),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy(HrmAttendanceApi.PunchRatePolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return ValueTask.CompletedTask;
    };
});

// Clean Architecture Layers
builder.Services.AddApplication();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPresentation();
builder.Services.AddHostedService<OnePortal.API.VirtualFitHoldWorker>();

var app = builder.Build();
// Validate key material after host/test configuration is complete and before accepting traffic.
_ = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);

// Initialization finishes before any endpoint accepts traffic.
await using (var initializationScope = app.Services.CreateAsyncScope())
{
    var database = initializationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var mode = builder.Configuration["DatabaseInitialization:Mode"] ?? (app.Environment.IsDevelopment() ? "Startup" : "Verify");
    if (mode == "Startup")
    {
        await OnePortal.Persistence.Initialization.DatabaseInitializer.InitializeAsync(database);
        await OnePortal.Persistence.Initialization.DatabaseInitializer.BootstrapAdministratorAsync(database, builder.Configuration);
    }
    else if (mode == "Verify")
    {
        if ((await database.Database.GetPendingMigrationsAsync()).Any()) throw new InvalidOperationException("Run the database initialization deployment step before starting this version.");
        if (await DatabaseInitializer.NeedsInitializationAsync(database))
            throw new InvalidOperationException("Required tenant initialization has not completed.");
    }
    else if (mode != "Disabled") throw new InvalidOperationException("Unknown database initialization mode.");

    if (app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("SeedData:Enabled"))
    {
        await using var landing = new ApplicationDbContext(database.GetOptions(), OnePortal.Application.Services.Tenancy.TenantContext.For(OnePortal.Domain.Entities.Tenancy.TenantDefaults.LandingId, "landing"));
        await DataSeeder.SeedAsync(landing, initializationScope.ServiceProvider.GetRequiredService<IPasswordHasher>());
        if (builder.Configuration.GetValue<bool>("SeedData:RestaurantDemo") &&
            !await database.Tenants.AsNoTracking().AnyAsync(tenant => tenant.Key == "bep-than"))
        {
            var tenantStore = initializationScope.ServiceProvider.GetRequiredService<ITenantStore>();
            var restaurantDemo = await tenantStore.CreateAsync("bep-than", "Bếp Than", ["restaurant"], "admin@template.com", CancellationToken.None);
            if (restaurantDemo.IsFailure) throw new InvalidOperationException("Could not initialize the local restaurant demo.");
        }
        if (builder.Configuration.GetValue<bool>("SeedData:HrmDemo") &&
            !await database.Tenants.AsNoTracking().AnyAsync(tenant => tenant.Key == "hrm-demo"))
        {
            var tenantStore = initializationScope.ServiceProvider.GetRequiredService<ITenantStore>();
            var hrmDemo = await tenantStore.CreateAsync("hrm-demo", "Minh Tâm", ["hrm"], "admin@template.com", CancellationToken.None);
            if (hrmDemo.IsFailure) throw new InvalidOperationException("Could not initialize the local HRM demo.");
        }
        if (builder.Configuration.GetValue<bool>("SeedData:IncludeCatalog", true)) await TemplateCatalogSeeder.SeedAsync(landing);
        await using var quoting = new ApplicationDbContext(database.GetOptions(), OnePortal.Application.Services.Tenancy.TenantContext.For(OnePortal.Domain.Entities.Tenancy.TenantDefaults.QuotingId, "quoting"));
        await QuotingSeeder.SeedAsync(quoting);
        await using var photoPrint = new ApplicationDbContext(database.GetOptions(), OnePortal.Application.Services.Tenancy.TenantContext.For(OnePortal.Domain.Entities.Tenancy.TenantDefaults.PhotoPrintId, "photoprint"));
        await using var virtualFit = new ApplicationDbContext(database.GetOptions(), OnePortal.Application.Services.Tenancy.TenantContext.For(OnePortal.Domain.Entities.Tenancy.TenantDefaults.VirtualFitId, "virtualfit"));
        var demoEmails = new List<string> { "admin@template.com", "user@template.com", "minhlinh@template.com" };
        var demoUsers = await database.Users.AsNoTracking().Where(user => demoEmails.Contains(user.Email) && user.IsActive).Select(user => new { user.Id, user.Role }).ToListAsync();
        foreach (var demoContext in new[] { landing, quoting, photoPrint, virtualFit })
        {
            var existing = await demoContext.TenantMemberships.Select(membership => membership.UserId).ToListAsync();
            foreach (var demoUser in demoUsers.Where(user => !existing.Contains(user.Id)))
                demoContext.TenantMemberships.Add(OnePortal.Domain.Entities.Tenancy.TenantMembership.Create(demoContext.CurrentTenantId, demoUser.Id, demoContext.CurrentAppKey, demoUser.Role));
            await demoContext.SaveChangesAsync();
        }
    }
}

// Configure Pipeline
app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "OnePortal API v1");
    });
}

app.UseCors("DefaultCorsPolicy");

// HTTPS terminates at the public edge; the private backend receives internal HTTP.
app.UseMiddleware<TenantRoutingMiddleware>();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseMiddleware<TenantAccessMiddleware>();
app.UseAuthorization();
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/exports/quotations"), branch => branch.UseStaticFiles());
var quotingImageDirectory = Path.Combine(AppContext.BaseDirectory, "wwwroot", "api", "v1", "quoting", "product-images");
if (Directory.Exists(quotingImageDirectory))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(quotingImageDirectory),
        RequestPath = "/api/v1/quoting/product-images"
    });
}

app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
app.MapGet("/health/ready", async (ApplicationDbContext database, CancellationToken token) =>
    await database.Database.CanConnectAsync(token) ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503));

// Map Minimal APIs
app.MapEndpoints();

app.Run();

public partial class Program { }
