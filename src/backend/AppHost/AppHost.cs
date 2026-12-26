var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 18 (Aspire's default image); one database, a schema per module. The volume keeps data between runs.
var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("vyatstat");

var api = builder.AddDotnetProject("api", "../Api/Api.csproj")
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

// The registration invite code (USE_CASES): start the resource in the dashboard, the link with the new code is
// in its log. It runs the same host as a CLI command, without the web server and the launch profile ports.
builder.AddDotnetProject("invite-code", "../Api/Api.csproj", options => options.ExcludeLaunchProfile = true)
    .WithArgs("invite-code", "generate")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(database)
    .WaitFor(api)
    .WithExplicitStart();

// Made-up users and events for development: start the resource in the dashboard once, the login and the password are in
// its log.
builder.AddDotnetProject("seed", "../Api/Api.csproj", options => options.ExcludeLaunchProfile = true)
    .WithArgs("seed")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(database)
    .WaitFor(api)
    .WithExplicitStart();

// The Angular dev server. Its proxy (proxy.conf.mjs) sends /api to the address of the API passed by the reference.
builder.AddJavaScriptApp("web", "../../frontend", "start")
    .WithPnpm()
    .WithHttpEndpoint(port: 4200, env: "PORT")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
