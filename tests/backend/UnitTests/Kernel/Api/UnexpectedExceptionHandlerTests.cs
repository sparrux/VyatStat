using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.UnitTests.Kernel.Api;

public sealed class UnexpectedExceptionHandlerTests
{
    static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExceptionInProduction_Handling_Returns500WithoutDetailAndLogsError()
    {
        using var host = new ApiTestHost("Production");
        var exception = new InvalidOperationException("Password for the database is wrong.");

        var (handled, response) = await HandleAsync(host, exception);

        handled.ShouldBeTrue();
        response.Status.ShouldBe(500);
        response.Json.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.Unexpected);
        response.Json.TryGetProperty("detail", out _).ShouldBeFalse();
        response.Body.ShouldNotContain("Password");
        var record = host.Services.GetFakeLogCollector().LatestRecord;
        record.Level.ShouldBe(LogLevel.Error);
        record.Exception.ShouldBeSameAs(exception);
    }

    [Fact]
    public async Task ExceptionInDevelopment_Handling_DetailHasMessage()
    {
        using var host = new ApiTestHost("Development");

        var (_, response) = await HandleAsync(host, new InvalidOperationException("Handler is not registered."));

        response.Status.ShouldBe(500);
        response.Json.GetProperty("detail").GetString().ShouldBe("Handler is not registered.");
    }

    [Fact]
    public async Task UnreadableRequest_Handling_ReturnsItsStatusWithBadRequestCodeWithoutErrorLog()
    {
        using var host = new ApiTestHost("Development");
        var exception = new BadHttpRequestException("Failed to read the request body as JSON.");

        var (handled, response) = await HandleAsync(host, exception);

        handled.ShouldBeTrue();
        response.Status.ShouldBe(400);
        response.Json.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.BadRequest);
        host.Services.GetFakeLogCollector().GetSnapshot().ShouldNotContain(record => record.Level == LogLevel.Error);
    }

    [Fact]
    public async Task RequestAbortedByClient_Handling_IsNotHandled()
    {
        using var host = new ApiTestHost();
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();

        var context = host.CreateContext();
        context.RequestAborted = aborted.Token;

        var (handled, _) = await HandleAsync(host, new OperationCanceledException(aborted.Token), context);

        handled.ShouldBeFalse();
        host.Services.GetFakeLogCollector().GetSnapshot().ShouldBeEmpty();
    }

    static async Task<(bool Handled, TestResponse Response)> HandleAsync(
        ApiTestHost host,
        Exception exception,
        HttpContext? context = null)
    {
        context ??= host.CreateContext();
        var handler = host.Services.GetServices<IExceptionHandler>().ShouldHaveSingleItem();

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken);

        return (handled, await TestResponse.ReadAsync(context));
    }
}
