using MassTransit;
using Microsoft.EntityFrameworkCore;
using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Aggregates;
using MoneyFellows.Transactions.Domain.Entities;
using MoneyFellows.Transactions.Infrastructure.Persistence.Outbox;

namespace MoneyFellows.Transactions.Infrastructure.Persistence;

public class TransactionsDbContext : DbContext, IUnitOfWork
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<TransactionItem> TransactionItems => Set<TransactionItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public TransactionsDbContext(DbContextOptions<TransactionsDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).ValueGeneratedNever();
            entity.Property(t => t.Reference).IsRequired().HasMaxLength(100);
            entity.Property(t => t.Currency).IsRequired().HasMaxLength(3);
            entity.Property(t => t.Status).IsRequired().HasConversion<string>();
            entity.Property(t => t.CorrelationId).HasMaxLength(100);
            entity.Property(t => t.CancellationReason).HasMaxLength(1000);
            entity.Property(t => t.FailureReason).HasMaxLength(1000);
            entity.Property(t => t.CreatedAt).IsRequired();
            entity.Property(t => t.UpdatedAt).IsRequired();

            entity.Ignore(t => t.TotalAmount);
            entity.Ignore(t => t.DomainEvents);

            entity.HasMany(t => t.Items)
                .WithOne()
                .HasForeignKey(i => i.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TransactionItem>(entity =>
        {
            entity.ToTable("TransactionItems");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id).ValueGeneratedNever();
            entity.Property(i => i.Description).IsRequired().HasMaxLength(500);
            entity.Property(i => i.Amount).IsRequired().HasPrecision(18, 2);
            entity.Property(i => i.Quantity).IsRequired();
            entity.Ignore(i => i.TotalPrice);
            entity.Ignore(i => i.DomainEvents);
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

        // MassTransit outbox entities (only for relational databases)
        if (!Database.IsInMemory())
        {
            modelBuilder.AddInboxStateEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.AddOutboxMessageEntity();
        }
    }
}
