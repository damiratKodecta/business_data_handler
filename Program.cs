


using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using business_data_handler.Services;
using business_data_handler.Interfaces;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddSingleton<IMoodysService, MoodysService>();
builder.Services.AddSingleton<IDatabaseService, SqlDatabaseService>();
builder.Services.AddSingleton(provider => new RedisCacheService(null, "appsettings.json"));
builder.Services.AddApplicationInsightsTelemetryWorkerService();

builder.Build().Run();
