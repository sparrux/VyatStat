using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventCreationTests
{
    [Fact]
    public void User_CreatingEvent_EventIsDraftWithClosedRegistration()
    {
        // When
        var item = Draft();

        // Then
        item.Status.ShouldBe(EventStatus.Draft);
        item.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
        item.CreatedAt.ShouldBe(Before);
        item.DeletedAt.ShouldBeNull();
    }

    [Fact]
    public void User_CreatingEvent_UserIsOnlyMemberWithCreatorAndOrganizerRoles()
    {
        // When
        var item = Draft();

        // Then
        var actor = item.Actors.ShouldHaveSingleItem();
        actor.UserId.ShouldBe(Creator);
        actor.JoinedAt.ShouldBe(Before);
        actor.IsCreator.ShouldBeTrue();
        actor.Roles.Select(assigned => assigned.Role.Kind)
            .ShouldBe([EventRoleKind.Creator, EventRoleKind.Organizer]);
    }

    [Fact]
    public void User_CreatingEvent_BuiltInRolesHaveDefaultPermissions()
    {
        // When
        var roles = Draft().Roles.ToDictionary(role => role.Kind, role => role.Permissions);

        // Then
        roles.Count.ShouldBe(3);
        roles[EventRoleKind.Creator].ShouldBe(EventPermissions.All);
        roles[EventRoleKind.Organizer].ShouldBe(EventPermissions.All with { CanManageRoles = false });
        roles[EventRoleKind.Participant].ShouldBe(EventPermissions.None);
    }

    // A flag added later must not be forgotten in EventPermissions.All.
    [Fact]
    public void AllPermissions_ReadingFlags_EveryFlagIsSet()
    {
        // When
        var flags = typeof(EventPermissions).GetProperties().Where(property => property.PropertyType == typeof(bool));

        // Then
        flags.ShouldAllBe(flag => (bool)flag.GetValue(EventPermissions.All)!);
    }
}
