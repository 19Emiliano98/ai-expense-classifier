using ExpenseClassifier.Api;
using ExpenseClassifier.Api.Endpoints;
using ExpenseClassifier.Application;
using ExpenseClassifier.Infrastructure;
using ExpenseClassifier.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services
    .AddApplication()
    .AddInfrastructure()
    .AddApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

app.MapApiDocumentation();
app.MapApiHealthChecks();
app.MapExpenseEndpoints();
app.MapCategoryEndpoints();

await app.Services.InitializeDatabaseAsync();
await app.RunAsync();
