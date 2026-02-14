using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Application.Abstractions;
using MoneyFellows.Transactions.Domain.Repositories;
using MoneyFellows.Transactions.Infrastructure.Messaging;
using MoneyFellows.Transactions.Infrastructure.Messaging.Consumers;
using MoneyFellows.Transactions.Infrastructure.Persistence;
using MoneyFellows.Transactions.Infrastructure.Persistence.Interceptors;
using MoneyFellows.Transactions.Infrastructure.Persistence.Repositories;

namespace MoneyFellows.Transactions.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTransactionsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<DomainEventDispatcher>();
        services.AddScoped<DomainEventSaveChangesInterceptor>();

        services.AddDbContext<TransactionsDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<DomainEventSaveChangesInterceptor>();
            options.UseNpgsql(configuration.GetConnectionString("TransactionsDb"))
                   .AddInterceptors(interceptor);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<TransactionsDbContext>());
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        services.AddMassTransit(x =>
        {
            x.AddConsumer<PaymentConfirmedConsumer>();
            x.AddConsumer<PaymentFailedConsumer>();

            x.SetKebabCaseEndpointNameFormatter();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(configuration.GetConnectionString("RabbitMq") ?? "rabbitmq://localhost", h =>
                {
                    h.Username("guest");
                    h.Password("guest");
                });

                cfg.UseMessageRetry(r => r.Intervals(
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromSeconds(15)));

                cfg.ConfigureEndpoints(context);
            });
        });

        services.AddHostedService<OutboxProcessor>();

        services.AddHealthChecks()
            .AddDbContextCheck<TransactionsDbContext>("transactions-db");

        return services;
    }
}
