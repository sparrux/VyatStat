using VyatStat.Api.ApiReference;
using VyatStat.Api.Cli;
using VyatStat.Events.Api.Endpoints;
using VyatStat.Events.Infrastructure;
using VyatStat.Identity.Api;
using VyatStat.Identity.Api.Endpoints;
using VyatStat.Identity.Infrastructure;
using VyatStat.Kernel.Api;
using VyatStat.Kernel.Api.Antiforgery;
using VyatStat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddKernelApi();

builder.AddIdentityModule();
builder.Services.AddIdentityApi();

builder.AddEventsModule();

if (InviteCodeCli.IsInvoked(args))
{
    InviteCodeCli.ConfigureLogging(builder.Logging);
}

if (ContractGeneration.IsRunning)
{
    ContractGeneration.RemoveHostedServices(builder.Services);
}

var app = builder.Build();

if (InviteCodeCli.IsInvoked(args))
{
    return await InviteCodeCli.Run(app.Services, args, Console.Out);
}

app.UseKernelApi();

// After UseKernelApi, which writes the body of 401 and 403. WebApplication would put them first by itself.
app.UseAuthentication();
app.UseAuthorization();

// The contract and its UI are for development only: other environments do not serve them.
if (app.Environment.IsDevelopment())
{
    app.MapApiReference();
}

app.MapDefaultEndpoints();

// Everything shared by the module endpoints goes on the root group (ADR-012).
var api = app.MapGroup("/api")
    .RequireAuthorization()
    .AddEndpointFilter<AntiforgeryFilter>();

api.MapIdentityEndpoints();
api.MapEventsEndpoints();

await app.RunAsync();

return 0;
