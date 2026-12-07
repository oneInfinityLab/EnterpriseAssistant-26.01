using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.RateLimiting;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Infrastructure.AI;
using EnterpriseAssistant.Infrastructure.Authentication;
using EnterpriseAssistant.Infrastructure.Configuration;
using EnterpriseAssistant.Infrastructure.Data;
using EnterpriseAssistant.Infrastructure.Knowledge;
using EnterpriseAssistant.Infrastructure.Persistence;
using EnterpriseAssistant.Plugins;
using EnterpriseAssistant.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

var azureAdSection = builder.Configuration.GetSection("AzureAd");
var useEntraId = !string.IsNullOrWhiteSpace(azureAdSection["Instance"])
    && !string.IsNullOrWhiteSpace(azureAdSection["TenantId"])
    && !string.IsNullOrWhiteSpace(azureAdSection["ClientId"]);

var allowDemoMode = builder.Configuration.GetValue<bool?>("Auth:AllowDemoMode")
    ?? builder.Environment.IsDevelopment();

if (useEntraId)
{
    builder.Services.AddAuthentication("OpenIdConnect")
        .AddMicrosoftIdentityWebApp(azureAdSection);
}
else if (builder.Environment.IsDevelopment() && allowDemoMode)
{
    builder.Services.AddAuthentication(DemoAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(
            DemoAuthenticationHandler.SchemeName,
            _ => { });
}
else
{
    throw new InvalidOperationException(
        "Microsoft Entra ID configuration (AzureAd:Instance, TenantId, ClientId) is required outside Development.");
}

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "EA.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.AddProblemDetails();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("ApiPolicy", limiterOptions =>
    {
        limiterOptions.PermitLimit = 60;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 10;
    });
});

builder.Services.Configure<AzureOpenAIOptions>(
    builder.Configuration.GetSection("AzureOpenAI"));

builder.Services.AddSingleton<KernelFactory>();
builder.Services.AddSingleton<AzureOpenAIService>();
builder.Services.AddScoped<IAssistantOrchestrator, AssistantOrchestrator>();
builder.Services.AddSingleton<IKnowledgeProvider, RagKnowledgeProvider>();
builder.Services.AddSingleton<KnowledgeSearchPlugin>();
builder.Services.AddSingleton<IConversationMemoryService, InMemoryConversationService>();
builder.Services.AddSingleton<IUserContextService, UserContextService>();

var persistenceProvider = builder.Configuration["Persistence:Provider"] ?? "Sqlite";
if (persistenceProvider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IIssueRepository, InMemoryIssueRepository>();
    builder.Services.AddSingleton<IPocRepository, InMemoryPocRepository>();
    builder.Services.AddSingleton<IWeekendExclusionRepository, InMemoryWeekendExclusionRepository>();
    builder.Services.AddSingleton<IAzureVmRepository, InMemoryAzureVmRepository>();
    builder.Services.AddSingleton<IAribaRepository, InMemoryAribaRepository>();
    builder.Services.AddSingleton<IActivityFeedService, ActivityFeedService>();
}
else
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=enterprise-assistant.db";

    builder.Services.AddDbContextFactory<EnterpriseAssistantDbContext>(options =>
        options.UseSqlite(connectionString));

    builder.Services.AddSingleton<IIssueRepository, EfIssueRepository>();
    builder.Services.AddSingleton<IPocRepository, EfPocRepository>();
    builder.Services.AddSingleton<IWeekendExclusionRepository, EfWeekendExclusionRepository>();
    builder.Services.AddSingleton<IAzureVmRepository, EfAzureVmRepository>();
    builder.Services.AddSingleton<IAribaRepository, EfAribaRepository>();
    builder.Services.AddSingleton<IActivityFeedService, EfActivityFeedService>();
}

builder.Services.AddSingleton<IssuePlugin>();
builder.Services.AddSingleton<PocPlugin>();
builder.Services.AddSingleton<WeekendExclusionPlugin>();
builder.Services.AddSingleton<AzureVmPlugin>();
builder.Services.AddSingleton<AribaPlugin>();
builder.Services.AddSingleton<PluginRegistry>();
builder.Services.AddSingleton<DashboardService>();
builder.Services.AddSingleton<AdaptiveCardBuilder>();

builder.Services.AddControllers();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("ConfiguredOrigins", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (!persistenceProvider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
{
    var dbFactory = app.Services.GetRequiredService<IDbContextFactory<EnterpriseAssistantDbContext>>();
    using var db = dbFactory.CreateDbContext();
    db.Database.Migrate();
}

var pluginRegistry = app.Services.GetRequiredService<PluginRegistry>();
pluginRegistry.RegisterPlugin(app.Services.GetRequiredService<KnowledgeSearchPlugin>());
pluginRegistry.RegisterPlugin(app.Services.GetRequiredService<IssuePlugin>());
pluginRegistry.RegisterPlugin(app.Services.GetRequiredService<PocPlugin>());
pluginRegistry.RegisterPlugin(app.Services.GetRequiredService<WeekendExclusionPlugin>());
pluginRegistry.RegisterPlugin(app.Services.GetRequiredService<AzureVmPlugin>());
pluginRegistry.RegisterPlugin(app.Services.GetRequiredService<AribaPlugin>());

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
    app.UseHttpsRedirection();
}
else
{
    app.UseExceptionHandler();
}

// Security headers middleware
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "style-src 'self' 'unsafe-inline'; " +
        "script-src 'self'; " +
        "img-src 'self' data:; " +
        "font-src 'self'; " +
        "connect-src 'self'; " +
        "frame-ancestors 'none'; " +
        "base-uri 'self'; " +
        "form-action 'self'";
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();

if (allowedOrigins.Length > 0)
{
    app.UseCors("ConfiguredOrigins");
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/antiforgery/token", (IAntiforgery antiforgery, HttpContext httpContext) =>
{
    var tokens = antiforgery.GetAndStoreTokens(httpContext);
    return Results.Ok(new { token = tokens.RequestToken });
}).RequireAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }

internal sealed class DemoAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Demo";

    public DemoAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "demo-user"),
            new Claim("oid", "demo-user"),
            new Claim(ClaimTypes.Name, "Demo User"),
            new Claim(ClaimTypes.Email, "demo@local")
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
