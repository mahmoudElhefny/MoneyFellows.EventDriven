using MoneyFellows.Shared.Kernel;
using MoneyFellows.Transactions.Domain.Aggregates;

namespace MoneyFellows.Transactions.Domain.Repositories;

public interface ITransactionRepository : IRepository<Transaction>
{
    Task<Transaction?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
}
