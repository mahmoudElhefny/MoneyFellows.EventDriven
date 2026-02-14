using MediatR;
using Microsoft.AspNetCore.Mvc;
using MoneyFellows.Transactions.Api.Models;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Application.UseCases.AddTransactionItem;
using MoneyFellows.Transactions.Application.UseCases.CancelTransaction;
using MoneyFellows.Transactions.Application.UseCases.CreateTransaction;
using MoneyFellows.Transactions.Application.UseCases.GetTransaction;
using MoneyFellows.Transactions.Application.UseCases.SubmitTransaction;

namespace MoneyFellows.Transactions.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(IMediator mediator, ILogger<TransactionsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTransactionRequest request, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();

        var command = new CreateTransactionCommand
        {
            Reference = request.Reference,
            Currency = request.Currency,
            CorrelationId = correlationId
        };

        var result = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetTransactionQuery { TransactionId = id }, cancellationToken);
        return result is not null ? Ok(result) : NotFound();
    }

    [HttpPost("{id:guid}/items")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddItem(Guid id, [FromBody] AddTransactionItemRequest request, CancellationToken cancellationToken)
    {
        var command = new AddTransactionItemCommand
        {
            TransactionId = id,
            Description = request.Description,
            Amount = request.Amount,
            Quantity = request.Quantity
        };

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        var command = new SubmitTransactionCommand { TransactionId = id };
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelTransactionRequest request, CancellationToken cancellationToken)
    {
        var command = new CancelTransactionCommand
        {
            TransactionId = id,
            Reason = request.Reason
        };

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}

public record CreateTransactionRequest
{
    public string Reference { get; init; } = string.Empty;
    public string Currency { get; init; } = "EGP";
}

public record AddTransactionItemRequest
{
    public string Description { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public int Quantity { get; init; }
}

public record CancelTransactionRequest
{
    public string Reason { get; init; } = string.Empty;
}


