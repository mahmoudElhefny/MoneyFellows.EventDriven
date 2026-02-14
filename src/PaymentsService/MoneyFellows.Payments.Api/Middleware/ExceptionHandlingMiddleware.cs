using System.Net;
using System.Text.Json;
using FluentValidation;
using MoneyFellows.Payments.Api.Models;
using MoneyFellows.Shared.Kernel;

namespace MoneyFellows.Payments.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, response) = exception switch
        {
            DomainException domainEx => (HttpStatusCode.BadRequest, new ErrorResponse
            {
                Error = "Domain Error",
                Message = domainEx.Message
            }),
            ValidationException validationEx => (HttpStatusCode.BadRequest, new ErrorResponse
            {
                Error = "Validation Error",
                Message = "One or more validation errors occurred.",
                Details = validationEx.Errors.Select(e => e.ErrorMessage).ToArray()
            }),
            _ => (HttpStatusCode.InternalServerError, new ErrorResponse
            {
                Error = "Internal Server Error",
                Message = "An unexpected error occurred."
            })
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception occurred");
        else
            _logger.LogWarning("Handled exception: {ExceptionType}: {Message}", exception.GetType().Name, exception.Message);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
