using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using VyatStat.Kernel.Api;

namespace VyatStat.UnitTests.Kernel.Api;

// Services of a host after AddKernelApi, and helpers that run a result or handler against a DefaultHttpContext and
// read the written response back.
sealed class ApiTestHost : IDisposable
{
    readonly ServiceProvider _provider;

    public ApiTestHost(string environmentName = "Production")
    {
        var services = new ServiceCollection();
        services.AddFakeLogging();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environmentName });
        services.AddKernelApi();

        _provider = services.BuildServiceProvider();
    }

    public IServiceProvider Services => _provider;

    public HttpContext CreateContext() =>
        new DefaultHttpContext { RequestServices = _provider, Response = { Body = new MemoryStream() } };

    public async Task<TestResponse> ExecuteAsync(IResult result)
    {
        var context = CreateContext();
        await result.ExecuteAsync(context);

        return await TestResponse.ReadAsync(context);
    }

    public void Dispose() => _provider.Dispose();
}
