var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 18 (Aspire's default image); one database, a schema per module. The volume keeps data between runs.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("vyatstat");

builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    // The API reference (Development only) is one click away in the dashboard.
    .WithUrls(context => context.Urls.Add(new ResourceUrlAnnotation
    {
        Url = "/scalar",
        DisplayText = "Scalar",
        Endpoint = context.GetEndpoint("http"),
    }));

builder.Build().Run();
