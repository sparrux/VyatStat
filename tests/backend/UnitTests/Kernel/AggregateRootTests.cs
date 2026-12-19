using VyatStat.Kernel.Domain;

namespace VyatStat.UnitTests.Kernel;

public sealed class AggregateRootTests
{
    [Fact]
    public void NewAggregate_Creating_HasNoDomainEvents()
    {
        var aggregate = new TestAggregate();

        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void SeveralRaisedEvents_ReadingDomainEvents_ReturnsThemInRaiseOrder()
    {
        var aggregate = new TestAggregate();
        var first = new SomethingHappened(1);
        var second = new SomethingHappened(2);
        var third = new SomethingHappened(3);

        aggregate.Happen(first);
        aggregate.Happen(second);
        aggregate.Happen(third);

        aggregate.DomainEvents.ShouldBe([first, second, third]);
    }

    [Fact]
    public void RaisedEvents_ClearingDomainEvents_DomainEventsAreEmpty()
    {
        var aggregate = new TestAggregate();
        aggregate.Happen(new SomethingHappened(1));
        aggregate.Happen(new SomethingHappened(2));

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void ClearedEvents_RaisingNewEvent_DomainEventsHaveOnlyNewEvent()
    {
        var aggregate = new TestAggregate();
        aggregate.Happen(new SomethingHappened(1));
        aggregate.ClearDomainEvents();
        var newEvent = new SomethingHappened(2);

        aggregate.Happen(newEvent);

        aggregate.DomainEvents.ShouldBe([newEvent]);
    }

    [Fact]
    public void NullEvent_Raising_ThrowsArgumentNullException()
    {
        var aggregate = new TestAggregate();

        Should.Throw<ArgumentNullException>(() => aggregate.Happen(null!));
        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void RaisedEvent_CastingDomainEventsToCollection_CollectionIsReadOnly()
    {
        var aggregate = new TestAggregate();
        aggregate.Happen(new SomethingHappened(1));

        var collection = aggregate.DomainEvents.ShouldBeAssignableTo<ICollection<IDomainEvent>>();

        collection.IsReadOnly.ShouldBeTrue();
        Should.Throw<NotSupportedException>(() => collection.Clear());
    }

    sealed record SomethingHappened(int Number) : IDomainEvent;

    sealed class TestAggregate : AggregateRoot
    {
        public void Happen(IDomainEvent domainEvent) => Raise(domainEvent);
    }
}
