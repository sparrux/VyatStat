using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using VyatStat.IntegrationTests.Kernel.TestModel;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.IntegrationTests.Kernel;

public sealed class ModuleDbContextTests(PostgresFixture postgres) : KernelDatabaseTest(postgres)
{
    [Fact]
    public async Task StartedHost_ReadingMigrations_NoneArePending()
    {
        var pending = await InScopeAsync(context => context.Database.GetPendingMigrationsAsync(CancellationToken));

        pending.ShouldBeEmpty();
    }

    [Fact]
    public async Task StartedHost_ReadingTables_TablesAndHistoryAreInModuleSchema()
    {
        var tables = await InScopeAsync(context => context.Database
            .SqlQuery<string>($"""
                SELECT table_name AS "Value" FROM information_schema.tables
                WHERE table_schema = {TestDbContext.Schema}
                """)
            .ToListAsync(CancellationToken));

        tables.ShouldBe(
            ["notes", "note_log", ModuleDbContextOptions.MigrationsHistoryTable],
            ignoreOrder: true);
    }

    [Fact]
    public async Task StartedHost_ReadingColumns_NamesAreSnakeCase()
    {
        var columns = await InScopeAsync(context => context.Database
            .SqlQuery<string>($"""
                SELECT column_name AS "Value" FROM information_schema.columns
                WHERE table_schema = {TestDbContext.Schema} AND table_name = 'notes'
                """)
            .ToListAsync(CancellationToken));

        columns.ShouldBe(["id", "title", "details_color", "edited_at", "deleted_at"], ignoreOrder: true);
    }

    // Otherwise an entity added to a loaded aggregate is updated instead of inserted.
    [Fact]
    public async Task Entity_ReadingModel_IdIsNotGeneratedByEfCore()
    {
        var id = await InScopeAsync(context =>
            Task.FromResult(context.Model.FindEntityType(typeof(Note))!.FindProperty(nameof(Note.Id))!));

        id.ValueGenerated.ShouldBe(ValueGenerated.Never);
    }

    [Fact]
    public async Task UtcTime_SavingAndReading_ComesBackAsUtc()
    {
        var note = await SaveNewNoteAsync();
        var editedAt = new DateTimeOffset(2027, 1, 10, 18, 30, 0, TimeSpan.Zero);

        await InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == note.Id, CancellationToken);
            saved.Edit(editedAt);
            await context.SaveChangesAsync(CancellationToken);
        });

        var read = await InScopeAsync(context =>
            context.Notes.AsNoTracking().SingleAsync(item => item.Id == note.Id, CancellationToken));

        read.EditedAt.ShouldBe(editedAt);
        read.EditedAt!.Value.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public async Task TimeWithNonZeroOffset_Saving_Throws()
    {
        var note = await SaveNewNoteAsync();

        await InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == note.Id, CancellationToken);
            saved.Edit(new DateTimeOffset(2027, 1, 10, 18, 30, 0, TimeSpan.FromHours(3)));

            var exception = await Should.ThrowAsync<DbUpdateException>(
                () => context.SaveChangesAsync(CancellationToken));
            exception.InnerException.ShouldBeOfType<ArgumentException>();
        });
    }
}
