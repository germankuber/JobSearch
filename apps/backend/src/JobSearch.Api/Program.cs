using System.Text.Json.Serialization;
using JobSearch.Api.Configuration;
using JobSearch.Api.Infrastructure.Logging;
using JobSearch.Data.Seeds;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog with colored console output
var enableColoredLogs = builder.Configuration.GetValue("ConsoleLogs:UseColors", true);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("SlimMessageBus", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatter: new StructuredLogFormatter(enableColoredLogs))
    .CreateLogger();

builder.Host.UseSerilog();

// Configure JSON serialization - enums as strings
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Add services
builder.Services.ConfigureEfCore(builder.Configuration);
builder.Services.ConfigureMediatR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "JobSearch API";
    config.Version = "v1";
    config.Description = "JobSearch API - Vertical Slice Architecture";
});

// Register application services
builder.Services.ConfigureServices(builder.Configuration);

// Configure Hangfire
builder.Services.ConfigureHangfire(builder.Configuration);

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Run database seeds
await DbSeederRunner.RunSeedsAsync(app.Services);

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
    app.UseHangfireDashboard();
}

app.UseCors("AllowFrontend");
app.MapFeatures();

Log.ForContext("event.module", "startup")
   .ForContext("event.name", "application_started")
   .Information("JobSearch API started");

app.Run();
