using System.Reflection;
using VyatStat.Kernel.Domain;

namespace VyatStat.UnitTests.Kernel;

public sealed class EntityTests
{
    [Fact]
    public void NewEntity_Creating_IdIsVersion7()
    {
        var entity = new FirstEntity();

        entity.Id.Version.ShouldBe(7);
    }

    [Fact]
    public void TwoNewEntities_Creating_IdsAreDifferent()
    {
        var first = new FirstEntity();
        var second = new FirstEntity();

        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void SameInstance_Comparing_IsEqual()
    {
        var entity = new FirstEntity();
        var sameReference = entity;

        entity.Equals(sameReference).ShouldBeTrue();
        (entity == sameReference).ShouldBeTrue();
    }

    [Fact]
    public void SameTypeAndId_Comparing_AreEqual()
    {
        var first = new FirstEntity();
        var second = WithId(new FirstEntity(), first.Id);

        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        (first == second).ShouldBeTrue();
        (first != second).ShouldBeFalse();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void SameTypeAndDifferentId_Comparing_AreNotEqual()
    {
        var first = new FirstEntity();
        var second = new FirstEntity();

        first.Equals(second).ShouldBeFalse();
        (first == second).ShouldBeFalse();
        (first != second).ShouldBeTrue();
    }

    [Fact]
    public void DifferentTypesAndSameId_Comparing_AreNotEqual()
    {
        var first = new FirstEntity();
        var second = WithId(new SecondEntity(), first.Id);

        first.Equals(second).ShouldBeFalse();
        (first == second).ShouldBeFalse();
        first.GetHashCode().ShouldNotBe(second.GetHashCode());
    }

    [Fact]
    public void EntityAndNull_Comparing_AreNotEqual()
    {
        var entity = new FirstEntity();
        FirstEntity? missing = null;

        entity.Equals(missing).ShouldBeFalse();
        entity.Equals((object?)null).ShouldBeFalse();
        (entity == missing).ShouldBeFalse();
        (missing == entity).ShouldBeFalse();
        (entity != missing).ShouldBeTrue();
    }

    [Fact]
    public void TwoNulls_Comparing_AreEqual()
    {
        FirstEntity? first = null;
        FirstEntity? second = null;

        (first == second).ShouldBeTrue();
        (first != second).ShouldBeFalse();
    }

    [Fact]
    public void EntityAndOtherObject_Comparing_AreNotEqual()
    {
        var entity = new FirstEntity();

        entity.Equals(entity.Id).ShouldBeFalse();
    }

    // Sets Id the way EF Core does when it materializes an entity: through the private setter.
    static TEntity WithId<TEntity>(TEntity entity, Guid id)
        where TEntity : Entity
    {
        var property = typeof(Entity).GetProperty(nameof(Entity.Id))!;
        property.SetValue(entity, id, BindingFlags.NonPublic | BindingFlags.Instance, null, null, null);

        return entity;
    }

    sealed class FirstEntity : Entity;

    sealed class SecondEntity : Entity;
}
