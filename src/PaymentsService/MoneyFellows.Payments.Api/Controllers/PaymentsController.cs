using MediatR;
using Microsoft.AspNetCore.Mvc;
using MoneyFellows.Payments.Api.Models;
using MoneyFellows.Payments.Application.DTOs;
using MoneyFellows.Payments.Application.UseCases.ConfirmPayment;
using MoneyFellows.Payments.Application.UseCases.FailPayment;
using MoneyFellows.Payments.Application.UseCases.StartPayment;

namespace MoneyFellows.Payments.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IMediator mediator, ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost("start")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Start([FromBody] StartPaymentRequest request, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();

        var command = new StartPaymentCommand
        {
            TransactionId = request.TransactionId,
            Amount = request.Amount,
            Currency = request.Currency,
            CorrelationId = correlationId
        };

        var result = await _mediator.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        var command = new ConfirmPaymentCommand { PaymentId = id };
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/fail")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Fail(Guid id, [FromBody] FailPaymentRequest request, CancellationToken cancellationToken)
    {
        var command = new FailPaymentCommand
        {
            PaymentId = id,
            Reason = request.Reason
        };

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}

public record StartPaymentRequest
{
    public Guid TransactionId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "EGP";
}

public record FailPaymentRequest
{
    public string Reason { get; init; } = string.Empty;
}
