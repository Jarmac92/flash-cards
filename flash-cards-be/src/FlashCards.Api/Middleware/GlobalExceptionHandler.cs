using FlashCards.Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FlashCards.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken ct)
    {
        switch (exception)
        {
            case ValidationException validationException:
                await HandleValidationException(
                    context,
                    validationException,
                    ct);
                return true;

            case ConflictException conflictException:
                await HandleConflictException(
                    context,
                    conflictException,
                    ct);
                return true;

            case NotFoundException notFoundException:
                await HandleNotFoundException(
                    context,
                    notFoundException,
                    ct
                );

                return true;

            case UpdateFailedException updateFailedException:
                await HandleUpdateFailedException(
                    context,
                    updateFailedException,
                    ct
                );

                return true;

            default:
                await HandleUnexpectedException(
                    context,
                    exception,
                    ct);
                return true;
        }
    }

    private static async Task WriteProblemDetailsAsync(
        HttpContext context,
        ProblemDetails problem,
        CancellationToken ct
    )
    {
        context.Response.StatusCode =
            problem.Status ?? StatusCodes.Status500InternalServerError;

        await context.Response.WriteAsJsonAsync(problem, ct);
    }

    private static async Task HandleValidationException(
        HttpContext context,
        ValidationException exception,
        CancellationToken ct)
    {
        var errors = exception.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToArray());

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed."
        };

        problem.Extensions["errors"] = errors;

        await WriteProblemDetailsAsync(context, problem, ct);
    }

    private static async Task HandleConflictException(
        HttpContext context,
        ConflictException exception,
        CancellationToken ct)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflict.",
            Detail = exception.Message
        };

        problem.Extensions["serverValue"] =
            exception.ServerValue;

        await WriteProblemDetailsAsync(context, problem, ct);
    }

    private static async Task HandleNotFoundException(
        HttpContext context,
        NotFoundException exception,
        CancellationToken ct)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Not Found",
            Detail = exception.Message
        };

        await WriteProblemDetailsAsync(context, problem, ct);
    }

    private static async Task HandleUpdateFailedException(
        HttpContext context,
        UpdateFailedException exception,
        CancellationToken ct)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Invalid Operation",
            Detail = exception.Message
        };

        await WriteProblemDetailsAsync(context, problem, ct);
    }

    private async Task HandleUnexpectedException(
        HttpContext context,
        Exception exception,
        CancellationToken ct)
    {
        _logger.LogError(
        exception,
        "Unhandled exception while processing {Method} {Path}",
        context.Request.Method,
        context.Request.Path);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred."
        };

        await WriteProblemDetailsAsync(context, problem, ct);
    }
}