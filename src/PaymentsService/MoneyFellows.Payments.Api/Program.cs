using Microsoft.EntityFrameworkCore;
using MoneyFellows.Payments.Api.Middleware;
using MoneyFellows.Payments.Application;
using MoneyFellows.Payments.Infrastructure;
using MoneyFellows.Payments.Infrastructure.Persistence;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Service", "PaymentsService")
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting Payments Service");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    builder.Services.AddPaymentsApplication();
    builder.Services.AddPaymentsInfrastructure(builder.Configuration);

    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // Auto-migrate database (skip for InMemory provider in testing)
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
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
    Log.Fatal(ex, "Payments Service terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

namespace MoneyFellows.Payments.Api
{
    public partial class Program { }
}
