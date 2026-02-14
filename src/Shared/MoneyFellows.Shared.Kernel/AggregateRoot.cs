namespace MoneyFellows.Shared.Kernel;

public abstract class AggregateRoot : Entity
{
    public DateTime CreatedAt { get; protected set; }
    public DateTime UpdatedAt { get; protected set; }

    protected AggregateRoot() : base()
    {
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    protected AggregateRoot(Guid id) : base(id)
    {
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    protected void SetUpdated()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
