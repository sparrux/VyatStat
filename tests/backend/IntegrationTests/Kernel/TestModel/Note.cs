using VyatStat.Kernel.Domain;

namespace VyatStat.IntegrationTests.Kernel.TestModel;

// A small aggregate that uses every Kernel convention: domain events, soft delete and an owned value.
sealed class Note : AggregateRoot, ISoftDeletable
{
    public Note(string title, NoteDetails details)
    {
        Title = title;
        Details = details;

        Raise(new NoteCreated(Id));
    }

    Note()
    {
    }

    public string Title { get; private set; } = string.Empty;

    public NoteDetails Details { get; private set; } = null!;

    public DateTimeOffset? EditedAt { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public void Rename(string title)
    {
        Title = title;

        Raise(new NoteRenamed(Id, title));
    }

    public void Edit(DateTimeOffset editedAt) => EditedAt = editedAt;

    public void Delete(DateTimeOffset now) => DeletedAt = now;
}

sealed class NoteDetails(string color)
{
    public string Color { get; private set; } = color;
}

sealed record NoteCreated(Guid NoteId) : IDomainEvent;

sealed record NoteRenamed(Guid NoteId, string Title) : IDomainEvent;

// Written by the event handlers, to see that their changes are saved with the aggregate.
sealed class NoteLogEntry(Guid noteId, string text) : Entity
{
    public Guid NoteId { get; private set; } = noteId;

    public string Text { get; private set; } = text;
}
