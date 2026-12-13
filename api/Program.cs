using api.BgWorkers;
using api.Data;
using api.Data.Seeds;
using api.Infrastructure.Authentication;
using api.Infrastructure.ErrorHandling;
using api.Infrastructure.Logging;
using api.Infrastructure.Mcp;
using api.Infrastructure.OpenApi;
using api.Infrastructure.Routing;
using api.Managers.DmrIngest;
using api.Managers.DmrIngest.Interfaces;
using api.Managers.Health;
using api.Managers.Health.Interfaces;
using api.Repositories.ApiKeys;
using api.Repositories.ApiKeys.Interfaces;
using api.Repositories.DmrDatasets;
using api.Repositories.DmrDatasets.Interfaces;
using api.Repositories.DmrWorkerRuns;
using api.Repositories.DmrWorkerRuns.Interfaces;
using api.Repositories.Logs;
using api.Repositories.Logs.Interfaces;
using api.Services.Ftp;
using api.Services.Ftp.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Protocol;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Navn og miljø-badge til OpenAPI og Swagger UI (swagger.md)
var apiName = builder.Configuration["Api:Name"] ?? "api";
var environmentName = builder.Environment.EnvironmentName;
var environmentBadgeColor = environmentName switch
{
    "Production" => "brightgreen",
    "Development" => "orange",
    _ => "yellow"
};
var environmentBadgeMarkdown =
    $"![{environmentName}](https://img.shields.io/badge/env-{Uri.EscapeDataString(environmentName)}-{environmentBadgeColor})";

// Serilog og log-database (logging.md)
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("ModelContextProtocol", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        // Bevidst afvigelse (api/.claude/CLAUDE.md): en log-linje kan søges frem med det samme.
        batchSize: 1,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false));

builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// OpenAPI (swagger.md)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<ApiKeySecuritySchemeTransformer>();
    options.AddOperationTransformer<AccessDescriptionTransformer>();
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = apiName;
        document.Info.Description = environmentBadgeMarkdown;
        document.Servers?.Clear();
        return Task.CompletedTask;
    });
});

// MCP-server på /mcp med samme nøgler, adgang og datakilder som API'et. Følger MCP-standarden med JSON-RPC 2.0 (mcp.md)
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation
        {
            Name = apiName,
            Version = typeof(McpGuide).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"
        };
        options.ServerInstructions = McpGuide.Instructions;
    })
    .WithHttpTransport(options => options.Stateless = true)
    .AddAuthorizationFilters()
    .WithRequestFilters(filters => filters.AddCallToolFilter(McpToolErrorFilter.Handle))
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly()
    .WithResources(McpGuide.CreateResources());

builder.Services.AddHttpClient();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<ApiDbContext>(options => options.UseSqlite(appDb.ToString()));

// Authentication (authentication.md)
builder.Services.AddAuthentication(ApiKeyAuthenticationOptions.Scheme)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationOptions.Scheme, null);

builder.Services.AddAuthorization(options =>
{
    // Alt kræver en nøgle, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.MasterKeyOnly, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Master));
});

// Repositories
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
builder.Services.AddScoped<IDmrDatasetRepository, DmrDatasetRepository>();
builder.Services.AddScoped<IDmrWorkerRunRepository, DmrWorkerRunRepository>();

// Managers
builder.Services.AddScoped<IHealthManager, HealthManager>();
builder.Services.AddScoped<IDmrIngestManager, DmrIngestManager>();

// Eksterne services
builder.Services.AddScoped<IFtpService, FtpService>();

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();
builder.Services.AddHostedService<DmrWorker>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);
}

// Exceptions og tomme 4xx/5xx-svar bliver til ProblemDetails (errorhandling.md)
app.UseExceptionHandler();
app.UseStatusCodePages();

// GET / og GET /api -> Swagger UI. OpenAPI og Swagger UI ligger under /api, og MCP ligger på /mcp (swagger.md).
app.Use(async (context, next) =>
{
    if (context.Request.Path.Value is "/" or "/api" or "/api/" && HttpMethods.IsGet(context.Request.Method))
    {
        context.Response.Redirect("/api/swagger");
        return;
    }

    await next();
});
app.MapOpenApi("/api/openapi/{documentName}.json").AllowAnonymous();
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "api/swagger";
    options.SwaggerEndpoint("/api/openapi/v1.json", apiName);
    options.DocumentTitle = apiName;
    options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    options.DefaultModelsExpandDepth(-1);
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// MCP-serveren. Kræver en gyldig nøgle, og hvert tool har samme [Authorize] som sin API-action (mcp.md).
app.MapMcp(McpPath.Prefix).RequireAuthorization();

app.Run();
