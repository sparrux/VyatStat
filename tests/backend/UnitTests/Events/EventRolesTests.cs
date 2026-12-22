using VyatStat.Events.Domain.Events;
using static VyatStat.UnitTests.Events.EventBuilder;

namespace VyatStat.UnitTests.Events;

public sealed class EventRolesTests
{
    const string Forbidden = "Events.Event.Forbidden";
    const string BeyondOwnPermissions = "Events.Role.BeyondOwnPermissions";
    const string CreatorFixed = "Events.Role.CreatorFixed";
    const string BuiltIn = "Events.Role.BuiltIn";

    static readonly EventPermissions _publisher = new() { CanPublish = true };
    static readonly EventPermissions _roleManager = new() { CanManageRoles = true, CanAssignRoles = true };

    public static TheoryData<string> Flags =>
        [.. typeof(EventPermissions).GetProperties().Where(IsFlag).Select(property => property.Name)];

    [Theory]
    [InlineData(EventStatus.Draft)]
    [InlineData(EventStatus.Published)]
    [InlineData(EventStatus.Ongoing)]
    public void UnfinishedEvent_CreatingEditingAssigningAndDeletingRole_RoleChanges(EventStatus status)
    {
        // Given
        var item = InStatus(status);
        var now = NowFor(status);
        var actor = AddStranger(item);

        // When, Then
        var role = item.CreateRole(" Cook ", _publisher, Creator, now).Value;
        (role.Name, role.Kind, role.Permissions).ShouldBe(("Cook", EventRoleKind.Custom, _publisher));

        item.EditRole(role.Id, "Chef", EventPermissions.All, Creator, now).IsError.ShouldBeFalse();
        (role.Name, role.Permissions).ShouldBe(("Chef", EventPermissions.All));

        item.AssignRoles(actor.Id, [role.Id, role.Id], Creator, now).IsError.ShouldBeFalse();
        RolesOf(actor).ShouldBe([role]);
        actor.Can(permissions => permissions.CanCancel).ShouldBeTrue();

        item.DeleteRole(role.Id, Creator, now).IsError.ShouldBeFalse();
        role.DeletedAt.ShouldBe(now);
        actor.Can(permissions => permissions.CanCancel).ShouldBeFalse();
    }

    [Theory]
    [InlineData(EventStatus.Completed)]
    [InlineData(EventStatus.Cancelled)]
    public void FinishedEvent_ChangingRoles_ReturnsReadOnlyError(EventStatus status)
    {
        // Given
        var item = InStatus(status);

        // When, Then
        Attempts(item, Creator, NowFor(status)).ShouldAllBe(code => code == "Events.Event.ReadOnly");
    }

    [Theory]
    [InlineData(EventPrivacy.Public, Forbidden)]
    [InlineData(EventPrivacy.Private, "Events.Event.NotFound")]
    public void UserWhoIsNotMember_ChangingRoles_ReturnsError(EventPrivacy privacy, string expected)
    {
        // Given
        var item = InStatus(EventStatus.Published, privacy);

        // When, Then
        Attempts(item, Stranger, Before).ShouldAllBe(code => code == expected);
    }

    [Fact]
    public void Participant_ChangingRoles_ReturnsForbidden()
    {
        // Given
        var item = Draft();
        AddStranger(item);

        // When, Then
        Attempts(item, Stranger, Before).ShouldAllBe(code => code == Forbidden);
    }

    [Fact]
    public void Organizer_ManagingRoles_ReturnsForbiddenButCanAssign()
    {
        // Given
        var item = Draft();
        var organizer = AddStranger(item);
        Assign(item, organizer, BuiltInRole(item, EventRoleKind.Organizer));
        var other = AddMember(item);

        // When, Then
        item.CreateRole("Cook", EventPermissions.None, Stranger, Before).FirstError.Code.ShouldBe(Forbidden);
        item.AssignRoles(other.Id, [BuiltInRole(item, EventRoleKind.Organizer).Id], Stranger, Before)
            .IsError.ShouldBeFalse();
        RolesOf(other).ShouldHaveSingleItem().Kind.ShouldBe(EventRoleKind.Organizer);
    }

    [Fact]
    public void Organizer_AssigningRoleWithRightTheyLack_ReturnsBeyondOwnPermissions()
    {
        // Given
        var item = Draft();
        var organizerRole = BuiltInRole(item, EventRoleKind.Organizer);
        var strong = item.CreateRole("Deputy", _roleManager, Creator, Before).Value;
        var organizer = AddStranger(item);
        Assign(item, organizer, organizerRole);
        var deputy = AddMember(item);
        Assign(item, deputy, strong);

        // When, Then
        item.AssignRoles(organizer.Id, [organizerRole.Id, strong.Id], Stranger, Before)
            .FirstError.Code.ShouldBe(BeyondOwnPermissions);
        item.AssignRoles(deputy.Id, [organizerRole.Id], Stranger, Before)
            .FirstError.Code.ShouldBe(BeyondOwnPermissions);
        RolesOf(organizer).ShouldBe([organizerRole]);
        RolesOf(deputy).ShouldBe([strong]);

        // The strong role does not change, so it does not matter.
        item.AssignRoles(deputy.Id, [strong.Id, organizerRole.Id], Stranger, Before).IsError.ShouldBeFalse();
        RolesOf(deputy).ShouldBe([strong, organizerRole], ignoreOrder: true);
    }

    [Fact]
    public void RoleManager_ChangingRightsTheyLack_ReturnsBeyondOwnPermissions()
    {
        // Given
        var item = Draft();
        var manager = item.CreateRole("Manager", _roleManager, Creator, Before).Value;
        var publisher = item.CreateRole("Publisher", _publisher, Creator, Before).Value;
        Assign(item, AddStranger(item), manager);

        // When, Then
        item.CreateRole("Mine", _publisher, Stranger, Before).FirstError.Code.ShouldBe(BeyondOwnPermissions);
        item.EditRole(manager.Id, "Manager", EventPermissions.All, Stranger, Before)
            .FirstError.Code.ShouldBe(BeyondOwnPermissions);
        item.EditRole(publisher.Id, "Publisher", EventPermissions.None, Stranger, Before)
            .FirstError.Code.ShouldBe(BeyondOwnPermissions);
        item.DeleteRole(publisher.Id, Stranger, Before).FirstError.Code.ShouldBe(BeyondOwnPermissions);
        manager.Permissions.ShouldBe(_roleManager);
        publisher.Permissions.ShouldBe(_publisher);
        publisher.DeletedAt.ShouldBeNull();

        // A right the user lacks may stay in the role.
        var extended = _publisher with { CanAssignRoles = true };
        item.EditRole(publisher.Id, "Speaker", extended, Stranger, Before).IsError.ShouldBeFalse();
        publisher.Permissions.ShouldBe(extended);
    }

    // Fails for a new flag that is missing in EventPermissions.Rights.
    [Theory]
    [MemberData(nameof(Flags))]
    public void RoleManagerWithoutFlag_CreatingRoleWithIt_ReturnsBeyondOwnPermissions(string flag)
    {
        // Given
        var wanted = new EventPermissions();
        typeof(EventPermissions).GetProperty(flag)!.SetValue(wanted, true);
        var owned = new EventPermissions { CanManageRoles = true };
        var item = Draft();
        Assign(item, AddStranger(item), item.CreateRole("Manager", owned, Creator, Before).Value);

        // When
        var result = item.CreateRole("New", wanted, Stranger, Before);

        // Then
        if (flag == nameof(EventPermissions.CanManageRoles))
        {
            result.IsError.ShouldBeFalse();
        }
        else
        {
            result.FirstError.Code.ShouldBe(BeyondOwnPermissions);
        }

        item.CreateRole("By creator", wanted, Creator, Before).IsError.ShouldBeFalse();
    }

    [Fact]
    public void CreatorRole_EditingDeletingGivingOrTakingAway_ReturnsError()
    {
        // Given
        var item = Draft();
        var role = BuiltInRole(item, EventRoleKind.Creator);
        var organizer = BuiltInRole(item, EventRoleKind.Organizer);
        var creator = item.Actors.Single();
        var other = AddStranger(item);

        // When, Then
        item.EditRole(role.Id, role.Name, EventPermissions.None, Creator, Before)
            .FirstError.Code.ShouldBe(CreatorFixed);
        item.DeleteRole(role.Id, Creator, Before).FirstError.Code.ShouldBe(BuiltIn);
        item.AssignRoles(other.Id, [role.Id], Creator, Before).FirstError.Code.ShouldBe(CreatorFixed);
        item.AssignRoles(creator.Id, [organizer.Id], Creator, Before).FirstError.Code.ShouldBe(CreatorFixed);

        // The other roles of the creator may change.
        item.AssignRoles(creator.Id, [role.Id], Creator, Before).IsError.ShouldBeFalse();
        RolesOf(creator).ShouldBe([role]);
    }

    [Theory]
    [InlineData(EventRoleKind.Organizer)]
    [InlineData(EventRoleKind.Participant)]
    public void BuiltInRole_Editing_OnlyPermissionsChange(EventRoleKind kind)
    {
        // Given
        var item = Draft();
        var role = BuiltInRole(item, kind);

        // When, Then
        item.EditRole(role.Id, "Other", _publisher, Creator, Before).FirstError.Code.ShouldBe(BuiltIn);
        item.DeleteRole(role.Id, Creator, Before).FirstError.Code.ShouldBe(BuiltIn);
        item.EditRole(role.Id, role.Name, _publisher, Creator, Before).IsError.ShouldBeFalse();
        role.Permissions.ShouldBe(_publisher);
        role.DeletedAt.ShouldBeNull();
    }

    [Fact]
    public void TakenName_CreatingOrRenaming_ReturnsNameTakenUntilRoleIsDeleted()
    {
        // Given
        const string NameTaken = "Events.Role.NameTaken";
        var item = Draft();
        var cook = item.CreateRole("Повар", EventPermissions.None, Creator, Before).Value;
        var medic = item.CreateRole("Медик", EventPermissions.None, Creator, Before).Value;

        // When, Then
        item.CreateRole(" ПОВАР ", EventPermissions.None, Creator, Before).FirstError.Code.ShouldBe(NameTaken);
        item.EditRole(medic.Id, "повар", EventPermissions.None, Creator, Before).FirstError.Code.ShouldBe(NameTaken);
        item.EditRole(cook.Id, "ПОВАР", EventPermissions.None, Creator, Before).IsError.ShouldBeFalse();

        item.DeleteRole(cook.Id, Creator, Before).IsError.ShouldBeFalse();
        item.CreateRole("Повар", EventPermissions.None, Creator, Before).IsError.ShouldBeFalse();
    }

    [Fact]
    public void RoleOfMembers_Deleting_OnlyMembersWithoutOtherRoleBecomeParticipants()
    {
        // Given
        var item = Draft();
        var organizer = BuiltInRole(item, EventRoleKind.Organizer);
        var role = item.CreateRole("Cook", EventPermissions.None, Creator, Before).Value;
        var onlyCook = AddStranger(item);
        Assign(item, onlyCook, role);
        var both = AddMember(item);
        Assign(item, both, role, organizer);

        // When
        item.DeleteRole(role.Id, Creator, Before).IsError.ShouldBeFalse();

        // Then
        RolesOf(onlyCook).ShouldHaveSingleItem().Kind.ShouldBe(EventRoleKind.Participant);
        RolesOf(both).ShouldBe([organizer]);
    }

    [Fact]
    public void NoRolesOrUnknownIds_AssigningEditingOrDeleting_ReturnsError()
    {
        // Given
        const string RoleNotFound = "Events.Role.NotFound";
        var item = Draft();
        var actor = AddStranger(item);
        var participant = BuiltInRole(item, EventRoleKind.Participant);
        var deleted = item.CreateRole("Cook", EventPermissions.None, Creator, Before).Value;
        item.DeleteRole(deleted.Id, Creator, Before).IsError.ShouldBeFalse();

        // When, Then
        item.AssignRoles(actor.Id, [], Creator, Before).FirstError.Code.ShouldBe("Events.Member.RolesRequired");
        item.AssignRoles(actor.Id, [participant.Id, deleted.Id], Creator, Before)
            .FirstError.Code.ShouldBe(RoleNotFound);
        item.EditRole(deleted.Id, "Cook", _publisher, Creator, Before).FirstError.Code.ShouldBe(RoleNotFound);
        item.DeleteRole(deleted.Id, Creator, Before).FirstError.Code.ShouldBe(RoleNotFound);
        RolesOf(actor).ShouldBe([participant]);

        item.Leave(Stranger, Before).IsError.ShouldBeFalse();
        item.AssignRoles(actor.Id, [participant.Id], Creator, Before)
            .FirstError.Code.ShouldBe("Events.Member.NotFound");
    }

    static bool IsFlag(System.Reflection.PropertyInfo property) => property.PropertyType == typeof(bool);

    static EventActor AddStranger(Event item) => item.AddActor(Stranger, Creator, Before).Value;

    static EventActor AddMember(Event item) => item.AddActor(Guid.CreateVersion7(), Creator, Before).Value;

    static EventRole BuiltInRole(Event item, EventRoleKind kind) => item.Roles.Single(role => role.Kind == kind);

    static IEnumerable<EventRole> RolesOf(EventActor actor) => actor.Roles.Select(assigned => assigned.Role);

    static void Assign(Event item, EventActor actor, params EventRole[] roles) =>
        item.AssignRoles(actor.Id, [.. roles.Select(role => role.Id)], Creator, Before).IsError.ShouldBeFalse();

    static List<string> Attempts(Event item, Guid userId, DateTimeOffset now)
    {
        var role = BuiltInRole(item, EventRoleKind.Participant);

        return
        [
            item.CreateRole("Cook", EventPermissions.None, userId, now).FirstError.Code,
            item.EditRole(role.Id, role.Name, EventPermissions.None, userId, now).FirstError.Code,
            item.DeleteRole(role.Id, userId, now).FirstError.Code,
            item.AssignRoles(item.Actors.First().Id, [role.Id], userId, now).FirstError.Code,
        ];
    }
}
