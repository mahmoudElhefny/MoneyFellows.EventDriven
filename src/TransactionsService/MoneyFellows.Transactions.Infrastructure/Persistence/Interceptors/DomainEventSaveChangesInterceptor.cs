using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MoneyFellows.Transactions.Infrastructure.Messaging;

namespace MoneyFellows.Transactions.Infrastructure.Persistence.Interceptors;

public class DomainEventSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly DomainEventDispatcher _dispatcher;

    public DomainEventSaveChangesInterceptor(DomainEventDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            await _dispatcher.DispatchAndSaveAsync(cancellationToken);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
