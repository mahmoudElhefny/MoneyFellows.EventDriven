namespace MoneyFellows.Transactions.Application.DTOs;

public record TransactionDto
{
    public Guid Id { get; init; }
    public string Reference { get; init; } = string.Empty;
    public string Currency { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public List<TransactionItemDto> Items { get; init; } = new();
}

public record TransactionItemDto
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public int Quantity { get; init; }
    public decimal TotalPrice { get; init; }
}
