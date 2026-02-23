using System.Threading.RateLimiting;
using System.Text;
using LicenseManagementSystem.Api.Authentication;
using LicenseManagementSystem.Api.Data;
using LicenseManagementSystem.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (connectionString?.Contains("Data Source=") == true || connectionString?.Contains(".db") == true)
        options.UseSqlite(connectionString);
    else
        options.UseSqlServer(connectionString);
});

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISubscriptionPackService, SubscriptionPackService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();

var rateLimitPermit = int.TryParse(builder.Configuration["RateLimiting:PermitLimit"], out var rl) ? rl : 100;
var rateLimitWindowSeconds = int.TryParse(builder.Configuration["RateLimiting:WindowSeconds"], out var rw) ? rw : 60;
var authRateLimitPermit = int.TryParse(builder.Configuration["RateLimiting:AuthPermitLimit"], out var arl) ? arl : 10;
var authRateLimitWindowSeconds = int.TryParse(builder.Configuration["RateLimiting:AuthWindowSeconds"], out var arw) ? arw : 60;

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var path = ctx.Request.Path.Value ?? "";
        var isAuthEndpoint = path.Contains("/admin/login", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/customer/login", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/customer/signup", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/sdk/auth/login", StringComparison.OrdinalIgnoreCase);
        var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var key = isAuthEndpoint ? "auth:" + ip : "api:" + ip;
        var opts = isAuthEndpoint
            ? new FixedWindowRateLimiterOptions { PermitLimit = authRateLimitPermit, Window = TimeSpan.FromSeconds(authRateLimitWindowSeconds) }
            : new FixedWindowRateLimiterOptions { PermitLimit = rateLimitPermit, Window = TimeSpan.FromSeconds(rateLimitWindowSeconds) };
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => opts);
    });
    options.OnRejected = async (ctx, _) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { success = false, message = "Too many requests. Please try again later." });
    };
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key required");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
})
.AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationOptions.DefaultScheme, _ => { });

builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "License Management System API",
        Version = "v1",
        Description = "REST API for licenses, subscriptions, and customers. Use Bearer token for /api/v1/* and X-API-Key for /sdk/v1/*."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        In = ParameterLocation.Header,
        Description = "JWT Bearer token. Example: Bearer {token}"
    });
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Name = "X-API-Key",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "API key from /sdk/auth/login"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseRateLimiter();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.EnsureAuditLogTableAsync();
    var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await SeedData.SeedAsync(db);
}

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "License Management System API v1");
    c.RoutePrefix = "swagger";
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
