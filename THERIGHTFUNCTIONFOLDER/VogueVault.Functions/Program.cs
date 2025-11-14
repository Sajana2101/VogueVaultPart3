using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VogueVaultPOE.Services;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();
builder.Services.AddHttpClient<FileShareService>();

// Register HttpClient and TableService
builder.Services
    .AddHttpClient()                  // <-- This registers HttpClient
    .AddSingleton<TableService>()     // <-- TableService will now get HttpClient injected
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

builder.Build().Run();
