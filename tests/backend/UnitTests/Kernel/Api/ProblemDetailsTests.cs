using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Kernel.Api.Responses;

namespace VyatStat.UnitTests.Kernel.Api;

// ProblemDetails written by the framework itself (unknown route, wrong method, authentication) go through
// IProblemDetailsService, as these tests do.
public sealed class ProblemDetailsTests : IDisposable
{
    readonly ApiTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [Theory]
    [InlineData(400, CommonErrorCodes.BadRequest)]
    [InlineData(401, CommonErrorCodes.Unauthorized)]
    [InlineData(403, CommonErrorCodes.Forbidden)]
    [InlineData(404, CommonErrorCodes.NotFound)]
    [InlineData(405, CommonErrorCodes.MethodNotAllowed)]
    [InlineData(415, CommonErrorCodes.BadRequest)]
    [InlineData(500, CommonErrorCodes.Unexpected)]
    [InlineData(503, CommonErrorCodes.Unexpected)]
    public void Status_GettingCommonCode_ReturnsCodeForStatus(int status, string expected)
    {
        CommonErrorCodes.ForStatus(status).ShouldBe(expected);
    }

    [Fact]
    public async Task ProblemWithoutCode_Writing_GetsCommonCodeByStatusAndTraceId()
    {
        var response = await WriteAsync(new ProblemDetails { Status = StatusCodes.Status404NotFound });

        response.Status.ShouldBe(404);
        response.Json.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.NotFound);
        response.Json.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task ProblemWithoutStatus_Writing_GetsCodeByResponseStatus()
    {
        var response = await WriteAsync(new ProblemDetails(), responseStatus: StatusCodes.Status405MethodNotAllowed);

        response.Json.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.MethodNotAllowed);
    }

    [Fact]
    public async Task ProblemWithCode_Writing_KeepsItsCode()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Extensions = { [ProblemDetailsKeys.Code] = "Common.Antiforgery" },
        };

        var response = await WriteAsync(problem);

        response.Json.GetProperty("code").GetString().ShouldBe("Common.Antiforgery");
    }

    async Task<TestResponse> WriteAsync(ProblemDetails problem, int? responseStatus = null)
    {
        var context = _host.CreateContext();
        context.Response.StatusCode = responseStatus ?? problem.Status ?? StatusCodes.Status500InternalServerError;
        var service = _host.Services.GetRequiredService<IProblemDetailsService>();

        await service.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });

        return await TestResponse.ReadAsync(context);
    }
}
