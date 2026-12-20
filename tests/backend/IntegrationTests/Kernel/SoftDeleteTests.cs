using Microsoft.EntityFrameworkCore;
using VyatStat.IntegrationTests.Kernel.TestModel;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.IntegrationTests.Kernel;

public sealed class SoftDeleteTests(PostgresFixture postgres) : KernelDatabaseTest(postgres)
{
    [Fact]
    public async Task DeletedNote_Querying_NotReturned()
    {
        var note = await SaveDeletedNoteAsync();

        var found = await InScopeAsync(context => context.Notes.AnyAsync(item => item.Id == note.Id, CancellationToken));

        found.ShouldBeFalse();
    }

    [Fact]
    public async Task DeletedNote_QueryingWithoutSoftDeleteFilter_Returned()
    {
        var note = await SaveDeletedNoteAsync();

        var found = await InScopeAsync(context => context.Notes
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .AnyAsync(item => item.Id == note.Id, CancellationToken));

        found.ShouldBeTrue();
    }

    [Fact]
    public async Task RemovedNote_Saving_RowKeptWithCurrentTime()
    {
        var note = await SaveNewNoteAsync();

        await RemoveAsync(note.Id);

        var deleted = await ReadIgnoringFilterAsync(note.Id);
        deleted.DeletedAt.ShouldBe(Time.GetUtcNow());
    }

    [Fact]
    public async Task NoteDeletedByDomainMethod_Removing_DomainTimeKept()
    {
        var note = await SaveNewNoteAsync();
        var domainTime = Time.GetUtcNow().AddMinutes(-5);

        await InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == note.Id, CancellationToken);
            saved.Delete(domainTime);
            context.Notes.Remove(saved);
            await context.SaveChangesAsync(CancellationToken);
        });

        var deleted = await ReadIgnoringFilterAsync(note.Id);
        deleted.DeletedAt.ShouldBe(domainTime);
    }

    [Fact]
    public async Task RemovedNoteWithOwnedValue_Saving_OwnedValueKept()
    {
        var note = await SaveNewNoteAsync();

        await RemoveAsync(note.Id);

        var deleted = await ReadIgnoringFilterAsync(note.Id);
        deleted.Details.Color.ShouldBe("green");
    }

    [Fact]
    public async Task ChangedAndRemovedNote_Saving_ChangeSaved()
    {
        var note = await SaveNewNoteAsync();
        var editedAt = Time.GetUtcNow().AddMinutes(-1);

        await InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == note.Id, CancellationToken);
            saved.Edit(editedAt);
            context.Notes.Remove(saved);
            await context.SaveChangesAsync(CancellationToken);
        });

        var deleted = await ReadIgnoringFilterAsync(note.Id);
        deleted.EditedAt.ShouldBe(editedAt);
        deleted.DeletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task RemovedEntityWithoutSoftDelete_Saving_RowDeleted()
    {
        var note = await SaveNewNoteAsync();

        await InScopeAsync(async context =>
        {
            var entries = await context.NoteLog.Where(entry => entry.NoteId == note.Id).ToListAsync(CancellationToken);
            context.NoteLog.RemoveRange(entries);
            await context.SaveChangesAsync(CancellationToken);
        });

        var left = await InScopeAsync(context =>
            context.NoteLog.CountAsync(entry => entry.NoteId == note.Id, CancellationToken));
        left.ShouldBe(0);
    }

    async Task<Note> SaveDeletedNoteAsync()
    {
        var note = await SaveNewNoteAsync();

        await InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == note.Id, CancellationToken);
            saved.Delete(Time.GetUtcNow());
            await context.SaveChangesAsync(CancellationToken);
        });

        return note;
    }

    Task RemoveAsync(Guid noteId) =>
        InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == noteId, CancellationToken);
            context.Notes.Remove(saved);
            await context.SaveChangesAsync(CancellationToken);
        });

    Task<Note> ReadIgnoringFilterAsync(Guid noteId) =>
        InScopeAsync(context => context.Notes
            .AsNoTracking()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .SingleAsync(item => item.Id == noteId, CancellationToken));
}
