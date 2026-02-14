using Microsoft.EntityFrameworkCore;
using MoneyFellows.Transactions.Api.Middleware;
using MoneyFellows.Transactions.Application;
using MoneyFellows.Transactions.Infrastructure;
using MoneyFellows.Transactions.Infrastructure.Persistence;
using Serilog;
using Serilog.Enrichers;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Service", "TransactionsService")
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting Transactions Service");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    builder.Services.AddTransactionsApplication();
    builder.Services.AddTransactionsInfrastructure(builder.Configuration);

    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // Auto-migrate database (skip for InMemory provider in testing)
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<TransactionsDbContext>();
        if (!db.Database.IsInMemory())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.MapControllers();
    app.MapHealthChecks("/health");

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Transactions Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

namespace MoneyFellows.Transactions.Api
{
    public partial class Program { }
}
