using MassTransit;
using Microsoft.EntityFrameworkCore;
using MoneyFellows.Payments.Domain.Aggregates;
using MoneyFellows.Payments.Infrastructure.Persistence.Outbox;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Infrastructure.Persistence;

public class PaymentsDbContext : DbContext, IUnitOfWork
{
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.Property(p => p.TransactionId).IsRequired();
            entity.Property(p => p.Amount).IsRequired().HasPrecision(18, 2);
            entity.Property(p => p.Currency).IsRequired().HasMaxLength(3);
            entity.Property(p => p.Status).IsRequired().HasConversion<string>();
            entity.Property(p => p.CorrelationId).HasMaxLength(100);
            entity.Property(p => p.FailureReason).HasMaxLength(1000);
            entity.Property(p => p.CreatedAt).IsRequired();
            entity.Property(p => p.UpdatedAt).IsRequired();
            entity.Ignore(p => p.DomainEvents);

            entity.HasIndex(p => p.TransactionId).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Type).IsRequired().HasMaxLength(500);
            entity.Property(o => o.Payload).IsRequired();
            entity.Property(o => o.CorrelationId).HasMaxLength(100);
            entity.Property(o => o.CreatedAt).IsRequired();
            entity.HasIndex(o => o.ProcessedAt);
        });

        if (!Database.IsInMemory())
        {
            modelBuilder.AddInboxStateEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.AddOutboxMessageEntity();
        }
    }
}
