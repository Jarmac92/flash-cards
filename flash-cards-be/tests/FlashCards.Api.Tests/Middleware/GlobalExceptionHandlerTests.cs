using System.Text.Json;
using FlashCards.Api.Middleware;
using FlashCards.Application.Common.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace FlashCards.Api.Tests.Middleware;

public class GlobalExceptionHandlerTests
{
    private readonly Mock<ILogger<GlobalExceptionHandler>> _logger;
    private readonly GlobalExceptionHandler _handler;

    public GlobalExceptionHandlerTests()
    {
        _logger = new Mock<ILogger<GlobalExceptionHandler>>();
        _handler = new GlobalExceptionHandler(_logger.Object);
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        return context;
    }

    private static async Task<ProblemDetails> ReadProblemDetails(
        HttpContext context)
    {
        context.Response.Body.Position = 0;

        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body);

        return problem!;
    }

    [Fact]
    public async Task Should_Return_Bad_Request_For_Validation_Exception()
    {
        var context = CreateContext();

        var exception = new ValidationException(
        [
            new ValidationFailure("Name", "Name is required."),
            new ValidationFailure("Name", "Name is too short."),
            new ValidationFailure("Id", "Id is required.")
        ]);

        var handled = await _handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);

        var problem = await ReadProblemDetails(context);

        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("Validation failed.", problem.Title);
    }

    [Fact]
    public async Task Should_Include_Validation_Errors()
    {
        var context = CreateContext();

        var exception = new ValidationException(
        [
            new ValidationFailure("Name", "Name is required."),
        new ValidationFailure("Name", "Name is too short.")
        ]);

        await _handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        var problem = await ReadProblemDetails(context);

        var errors = (JsonElement)problem.Extensions["errors"]!;

        var nameErrors = errors
            .GetProperty("Name")
            .EnumerateArray()
            .Select(x => x.GetString()!)
            .ToArray();

        Assert.Equal(
            ["Name is required.", "Name is too short."],
            nameErrors);
    }

    [Fact]
    public async Task Should_Return_Conflict_With_Server_Value()
    {
        var context = CreateContext();

        var serverValue = new[]
        {
            new { Id = Guid.NewGuid(), Version = 2 }
        };

        var exception = new ConflictException<object[]>(
            "The card has been modified.",
            serverValue);

        var handled = await _handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);

        var problem = await ReadProblemDetails(context);

        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("Conflict.", problem.Title);
        Assert.Equal("The card has been modified.", problem.Detail);

        var value = (JsonElement)problem.Extensions["serverValue"]!;

        Assert.Equal(JsonValueKind.Array, value.ValueKind);
        Assert.Single(value.EnumerateArray());
    }

    [Fact]
    public async Task Should_Return_Not_Found()
    {
        var context = CreateContext();

        var exception = new NotFoundException(
            "The card was not found.");

        var handled = await _handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);

        var problem = await ReadProblemDetails(context);

        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
        Assert.Equal("Not Found", problem.Title);
        Assert.Equal("The card was not found.", problem.Detail);
    }

    [Fact]
    public async Task Should_Return_UpdateFailed()
    {
        var context = CreateContext();

        var exception = new UpdateFailedException(
            "The card was not found.");

        var handled = await _handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        var problem = await ReadProblemDetails(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.Equal("Invalid Operation", problem.Title);
        Assert.Equal("The card was not found.", problem.Detail);
    }

    [Fact]
    public async Task Should_Return_Internal_Server_Error_For_Unexpected_Exception()
    {
        var context = CreateContext();
        context.Request.Method = "GET";
        context.Request.Path = "/test";

        var exception = new InvalidOperationException("Something exploded.");

        var handled = await _handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);

        var problem = await ReadProblemDetails(context);

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            problem.Status);

        Assert.Equal(
            "An unexpected error occurred.",
            problem.Title);

        Assert.Null(problem.Detail);

        _logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString() ==
                        "Unhandled exception while processing GET /test"),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}

