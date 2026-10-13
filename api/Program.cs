using api.BgWorkers;
using api.Data;
using api.Data.Seeds;
using api.Infrastructure.Authentication;
using api.Infrastructure.ErrorHandling;
using api.Infrastructure.Logging;
using api.Infrastructure.OpenApi;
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
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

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

// Serilog + log.db
var logDatabaseSettings = new LogDatabaseSettings
{
    DatabasePath = Path.Combine(builder.Environment.ContentRootPath, "app_dbs", "log.db")
};
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);

builder.Host.UseSerilog((_, services, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    // Deliberate deviation (see .claude/CLAUDE.md): EF Core logs every SQL command at Information, and
    // every authenticated request queries ApiKeys.
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    // rollOver: false — never backup files; LogCleanupWorker keeps the file under MaxSizeBytes instead.
    // maxDatabaseSize (MB) is set above that limit so the sink never starts discarding events first.
    // batchSize: 1 — a log line is searchable via /Logs/Search right after it is written.
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: logDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        batchSize: 1,
        maxDatabaseSize: (uint)(logDatabaseSettings.MaxSizeBytes * 2 / (1024 * 1024)),
        rollOver: false));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<ApiKeySecuritySchemeTransformer>();
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = apiName;
        document.Info.Description = environmentBadgeMarkdown;
        document.Servers?.Clear();
        return Task.CompletedTask;
    });
});

builder.Services.AddHttpClient();

var appDbConnectionString = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default"));
appDbConnectionString.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDbConnectionString.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDbConnectionString.DataSource)!);
builder.Services.AddDbContext<ApiDbContext>(options => options.UseSqlite(appDbConnectionString.ToString()));

builder.Services
    .AddAuthentication(ApiKeyAuthenticationOptions.SchemeName)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationOptions.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    // Every endpoint requires a valid key (master or standard) unless it says [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder(ApiKeyAuthenticationOptions.SchemeName)
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.MasterKeyOnly, policy => policy
        .AddAuthenticationSchemes(ApiKeyAuthenticationOptions.SchemeName)
        .RequireAuthenticatedUser()
        .RequireClaim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.MasterKeyType));
});

// Repositories
builder.Services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IDmrDatasetRepository, DmrDatasetRepository>();
builder.Services.AddScoped<IDmrWorkerRunRepository, DmrWorkerRunRepository>();

// Managers
builder.Services.AddScoped<IHealthManager, HealthManager>();
builder.Services.AddScoped<IDmrIngestManager, DmrIngestManager>();

// External services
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

app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/" && HttpMethods.IsGet(context.Request.Method))
    {
        context.Response.Redirect("/swagger");
        return;
    }

    await next();
});

app.MapOpenApi().AllowAnonymous();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", apiName);
    options.DocumentTitle = apiName;
    options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    options.DefaultModelsExpandDepth(-1);
});

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
