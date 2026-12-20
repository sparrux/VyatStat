using VyatStat.Kernel.Api;
using VyatStat.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddKernelApi();

var app = builder.Build();

app.UseKernelApi();

app.MapDefaultEndpoints();

app.Run();
