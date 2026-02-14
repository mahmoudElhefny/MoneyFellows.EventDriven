using Microsoft.EntityFrameworkCore;
using MoneyFellows.Transactions.Domain.Aggregates;
using MoneyFellows.Transactions.Domain.Repositories;

namespace MoneyFellows.Transactions.Infrastructure.Persistence.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly TransactionsDbContext _context;

    public TransactionRepository(TransactionsDbContext context)
    {
        _context = context;
    }

    public async Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Transactions.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<Transaction?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Transactions
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task AddAsync(Transaction entity, CancellationToken cancellationToken = default)
    {
        await _context.Transactions.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(Transaction entity, CancellationToken cancellationToken = default)
    {
        // If the entity is already tracked (loaded via query), change tracking handles updates.
        // Only call Update() for detached entities to avoid marking new child entities as Modified.
        var entry = _context.Entry(entity);
        if (entry.State == EntityState.Detached)
        {
            _context.Transactions.Update(entity);
        }

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Transaction>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Transactions
            .Include(t => t.Items)
            .ToListAsync(cancellationToken);
    }
}
