using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VyatStat.Identity.Infrastructure.Persistence;

namespace VyatStat.FunctionalTests.Identity;

public sealed class IdentityDatabaseTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    [Fact]
    public async Task StartedHost_ComparingModelWithMigrations_HasNoPendingChanges()
    {
        // Given
        await using var scope = api.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();

        // When
        var pending = context.Database.HasPendingModelChanges();
        var notApplied = await context.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);

        // Then
        pending.ShouldBeFalse("The Identity model changed without a migration: run dotnet ef migrations add.");
        notApplied.ShouldBeEmpty();
    }
}
