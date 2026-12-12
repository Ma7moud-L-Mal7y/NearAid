using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NearAid.Api.Hubs;
using NearAid.Api.Data;
using NearAid.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default"),
        x => x.UseNetTopologySuite()));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Admin/Account/Login";
    options.AccessDeniedPath = "/Admin/Account/AccessDenied";
});

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? (builder.Environment.IsDevelopment()
        ? "NearAid_Dev_Fallback_Jwt_Signing_Key_Change_In_UserSecrets_32+"
        : throw new InvalidOperationException("Jwt:Key must be configured."));

builder.Services.AddAuthentication(options =>
{
    // Route /api/* requests to JWT Bearer, and browser/Admin requests to Identity Cookies.
    // Explicitly override DefaultAuthenticateScheme because AddIdentity sets it to cookies.
    options.DefaultScheme = "SmartScheme";
    options.DefaultAuthenticateScheme = "SmartScheme";
    options.DefaultChallengeScheme = "SmartScheme";
})
.AddPolicyScheme("SmartScheme", "JWT or Cookie", options =>
{
    options.ForwardDefaultSelector = context =>
        context.Request.Path.StartsWithSegments("/api")
        || context.Request.Path.StartsWithSegments("/hubs")
            ? JwtBearerDefaults.AuthenticationScheme
            : IdentityConstants.ApplicationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "NearAid.Api",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "NearAid.Client",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        // Student C – M2: SignalR uses the "sub" claim to identify users.
        NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier
    };

    // Student C – M2: SignalR WebSocket connections cannot send HTTP headers,
    // so the JWT token is passed as a query string parameter.
    // This event reads it from ?access_token=... and sets it as the bearer token.
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            // Only read the token from query string for hub endpoints
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("auth", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 10;
        opt.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("upload", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 10;
        opt.QueueLimit = 0;
    });
});

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddSingleton<DocumentStorageService>();
builder.Services.AddScoped<MedicMatchingService>();
builder.Services.AddScoped<AlertLifecycleService>();
builder.Services.AddHostedService<AlertSearchBackgroundService>();

// Student C – M2/M3: FCM push notifications, verification notifier, and real-time alert notifier
builder.Services.AddScoped<FcmNotificationService>();
builder.Services.AddScoped<VerificationNotifier>();
builder.Services.AddScoped<AlertNotifier>();

builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();

// SignalR for real-time alert lifecycle (Module C)
// M2: authenticated connections via JWT Bearer token
builder.Services.AddSignalR();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider, builder.Configuration, app.Environment);
    app.MapOpenApi();
    app.MapScalarApiReference();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Medics}/{action=Index}/{id?}");

app.MapControllers();

// Map the SignalR AlertHub (Module C – real-time alert lifecycle)
app.MapHub<AlertHub>("/hubs/alert");

app.Run();
