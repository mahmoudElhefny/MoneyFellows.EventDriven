using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MoneyFellows.Payments.Application.Abstractions;
using MoneyFellows.Payments.Domain.Repositories;
using MoneyFellows.Payments.Infrastructure.Messaging;
using MoneyFellows.Payments.Infrastructure.Messaging.Consumers;
using MoneyFellows.Payments.Infrastructure.Persistence;
using MoneyFellows.Payments.Infrastructure.Persistence.Interceptors;
using MoneyFellows.Payments.Infrastructure.Persistence.Repositories;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<Messaging.DomainEventDispatcher>();
        services.AddScoped<DomainEventSaveChangesInterceptor>();

        services.AddDbContext<PaymentsDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<DomainEventSaveChangesInterceptor>();
            options.UseNpgsql(configuration.GetConnectionString("PaymentsDb"))
                   .AddInterceptors(interceptor);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PaymentsDbContext>());
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        services.AddMassTransit(x =>
        {
            x.AddConsumer<TransactionSubmittedConsumer>();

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
            .AddDbContextCheck<PaymentsDbContext>("payments-db");

        return services;
    }
}
