using VyatStat.Kernel.Application.DomainEvents;

namespace VyatStat.IntegrationTests.Kernel.TestModel;

sealed class NoteCreatedHandler(TestDbContext context) : IDomainEventHandler<NoteCreated>
{
    public Task HandleAsync(NoteCreated domainEvent, CancellationToken cancellationToken)
    {
        context.NoteLog.Add(new NoteLogEntry(domainEvent.NoteId, "created"));

        return Task.CompletedTask;
    }
}

// Titles drive the scenarios: "throw" fails the save, "next: <title>" renames again in the next round, "cycle"
// renames forever.
sealed class NoteRenamedHandler(TestDbContext context) : IDomainEventHandler<NoteRenamed>
{
    public const string Throw = "throw";
    public const string Cycle = "cycle";
    public const string NextPrefix = "next: ";

    public async Task HandleAsync(NoteRenamed domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent.Title == Throw)
        {
            throw new InvalidOperationException("Handler failed.");
        }

        context.NoteLog.Add(new NoteLogEntry(domainEvent.NoteId, $"renamed: {domainEvent.Title}"));

        var note = await context.Notes.FindAsync([domainEvent.NoteId], cancellationToken);

        if (domainEvent.Title == Cycle)
        {
            note!.Rename(Cycle);
        }
        else if (domainEvent.Title.StartsWith(NextPrefix, StringComparison.Ordinal))
        {
            note!.Rename(domainEvent.Title[NextPrefix.Length..]);
        }
    }
}
