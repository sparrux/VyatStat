using Microsoft.EntityFrameworkCore;
using VyatStat.IntegrationTests.Kernel.TestModel;

namespace VyatStat.IntegrationTests.Kernel;

public sealed class DomainEventsTests(PostgresFixture postgres) : KernelDatabaseTest(postgres)
{
    [Fact]
    public async Task NewNote_Saving_HandlerChangeSavedWithNote()
    {
        var note = await SaveNewNoteAsync();

        var log = await ReadLogAsync(note.Id);

        log.ShouldBe(["created"]);
    }

    [Fact]
    public async Task NoteWithEvents_Saving_EventsCleared()
    {
        var note = await SaveNewNoteAsync();

        note.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task ThrowingHandler_Saving_NothingSaved()
    {
        var note = await SaveNewNoteAsync("Before");

        await InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == note.Id, CancellationToken);
            saved.Rename(NoteRenamedHandler.Throw);

            await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync(CancellationToken));
        });

        var read = await ReadNoteAsync(note.Id);
        read.Title.ShouldBe("Before");
        (await ReadLogAsync(note.Id)).ShouldBe(["created"]);
    }

    [Fact]
    public async Task HandlerRaisingEvent_Saving_NextRoundDispatchedAndSaved()
    {
        var note = await SaveNewNoteAsync();

        await RenameAsync(note.Id, $"{NoteRenamedHandler.NextPrefix}Final");

        var read = await ReadNoteAsync(note.Id);
        read.Title.ShouldBe("Final");
        (await ReadLogAsync(note.Id)).ShouldBe(
            ["created", $"renamed: {NoteRenamedHandler.NextPrefix}Final", "renamed: Final"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task HandlersRaisingEventsForever_Saving_Throws()
    {
        var note = await SaveNewNoteAsync();

        await Should.ThrowAsync<InvalidOperationException>(() => RenameAsync(note.Id, NoteRenamedHandler.Cycle));

        (await ReadNoteAsync(note.Id)).Title.ShouldBe("Note");
    }

    [Fact]
    public async Task PendingEvents_SavingSynchronously_Throws()
    {
        await InScopeAsync(context =>
        {
            context.Notes.Add(new Note("Sync", new NoteDetails("red")));

            Should.Throw<InvalidOperationException>(() => context.SaveChanges());

            return Task.CompletedTask;
        });
    }

    Task RenameAsync(Guid noteId, string title) =>
        InScopeAsync(async context =>
        {
            var saved = await context.Notes.SingleAsync(item => item.Id == noteId, CancellationToken);
            saved.Rename(title);
            await context.SaveChangesAsync(CancellationToken);
        });

    Task<Note> ReadNoteAsync(Guid noteId) =>
        InScopeAsync(context => context.Notes.AsNoTracking().SingleAsync(item => item.Id == noteId, CancellationToken));

    Task<List<string>> ReadLogAsync(Guid noteId) =>
        InScopeAsync(context => context.NoteLog
            .Where(entry => entry.NoteId == noteId)
            .Select(entry => entry.Text)
            .ToListAsync(CancellationToken));
}
