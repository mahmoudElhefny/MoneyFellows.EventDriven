using MoneyFellows.Payments.Domain.Aggregates;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Domain.Repositories;

public interface IPaymentRepository : IRepository<Payment>
{
    Task<Payment?> GetByTransactionIdAsync(Guid transactionId, CancellationToken cancellationToken = default);
}
