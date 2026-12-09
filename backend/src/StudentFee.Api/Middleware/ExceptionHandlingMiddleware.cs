using Microsoft.EntityFrameworkCore;
using Npgsql;
using StackExchange.Redis;
using StudentFee.Api.Contracts;
using StudentFee.Domain;

namespace StudentFee.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex) when (!ctx.Response.HasStarted)
        {
            var (status, code, message) = Map(ex);
            if (status >= 500) _logger.LogError(ex, "Unhandled error on {Path}", ctx.Request.Path);
            else _logger.LogWarning("{Code} on {Path}: {Message}", code, ctx.Request.Path, message);

            ctx.Response.StatusCode = status;
            await ctx.Response.WriteAsJsonAsync(new ErrorResponse(code, message));
        }
    }

    private static (int Status, string Code, string Message) Map(Exception ex) => ex switch
    {
        ValidationFailedException e => (400, "validation_error", e.Message),
        NotFoundException e => (404, "not_found", e.Message),
        ConflictException e => (409, "conflict", e.Message),
        OverpaymentException e => (422, "overpayment", e.Message),
        LockUnavailableException e => (503, "busy", e.Message),
        DbUpdateConcurrencyException => (409, "conflict",
            "This record was changed by someone else. Please refresh and try again."),
        DbUpdateException { InnerException: PostgresException { SqlState: "23505" } } => (409, "conflict",
            "A record with the same values already exists."),
        RedisException => (503, "dependency_unavailable",
            "Payments are temporarily unavailable. Please try again in a moment."),
        OperationCanceledException => (499, "cancelled", "The request was cancelled."),
        _ => (500, "server_error", "Something went wrong on the server. Please try again.")
    };
}
