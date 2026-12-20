var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 18 (Aspire's default image); one database, a schema per module. The volume keeps data between runs.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("vyatstat");

builder.AddDotnetProject("api", "../Api/Api.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

builder.Build().Run();
