using snowcoreBlog.Backend.ConsentManagement.Extensions.Startup;

var builder = WebApplication.CreateSlimBuilder(args);

// Hosting configuration
builder.UseHostingConfiguration();

// Service defaults and OpenTelemetry
builder.UseServiceDefaultsConfiguration();
builder.Services.AddOpenTelemetryConfiguration();

// PostgreSQL and Marten
builder.AddNpgsqlDataSourceConfiguration("db-consent-entities");
builder.Services.AddMartenConfiguration();

// Hosting options
builder.Services.AddHostingConfiguration();

// Core services
builder.Services.AddCoreServicesConfiguration();

// FastEndpoints
builder.Services.AddFastEndpointsConfiguration();

// TickerQ: scheduler for the consent retention pass (RetireStaleConsentJob.DailyCronExpression)
builder.Services.AddTickerQConfiguration(builder.Configuration);

var app = builder.Build();

// Middleware pipeline
app.UseApplicationMiddleware();

// Endpoints
app.MapEndpoints();

// TickerQ: retention cron seeding, scheduler start
await app.UseTickerQConfigurationAsync();

await app.RunApplicationAsync();