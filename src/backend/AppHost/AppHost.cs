var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
