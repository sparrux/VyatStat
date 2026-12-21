using Scalar.AspNetCore;
using VyatStat.Api.Cli;
using VyatStat.Identity.Api.Endpoints;
using VyatStat.Identity.Infrastructure;
using VyatStat.Kernel.Api;
using VyatStat.Kernel.Api.Antiforgery;
using VyatStat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddKernelApi();

builder.AddIdentityModule();

if (InviteCodeCli.IsInvoked(args))
{
    InviteCodeCli.ConfigureLogging(builder.Logging);
}

var app = builder.Build();

if (InviteCodeCli.IsInvoked(args))
{
    return await InviteCodeCli.Run(app.Services, args);
}

app.UseKernelApi();

// The contract and its UI are for development only: other environments do not serve them.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();

// Everything shared by the module endpoints goes on the root group (ADR-012).
var api = app.MapGroup("/api")
    .AddEndpointFilter<AntiforgeryFilter>();

api.MapIdentityEndpoints();

await app.RunAsync();

return 0;
