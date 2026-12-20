using Scalar.AspNetCore;
using VyatStat.Kernel.Api;
using VyatStat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddKernelApi();

var app = builder.Build();

app.UseKernelApi();

// The contract and its UI are for development only: other environments do not serve them.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapDefaultEndpoints();

app.Run();
