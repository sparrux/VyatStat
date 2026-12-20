using Microsoft.Extensions.Time.Testing;
using VyatStat.Identity.Domain.Invites;

namespace VyatStat.UnitTests.Identity;

public sealed class RegistrationInviteTests
{
    readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

    [Fact]
    public void NoInvite_Creating_CodeIsUrlSafeAndTimeIsNow()
    {
        // When
        var invite = RegistrationInvite.Create(_time);

        // Then
        invite.Code.Length.ShouldBe(RegistrationInvite.CodeLength);
        invite.Code.ShouldAllBe(character => char.IsAsciiLetterOrDigit(character) || character == '-' || character == '_');
        invite.CreatedAt.ShouldBe(_time.GetUtcNow());
    }

    [Fact]
    public void TwoInvites_Creating_CodesDiffer()
    {
        // When
        var first = RegistrationInvite.Create(_time);
        var second = RegistrationInvite.Create(_time);

        // Then
        first.Code.ShouldNotBe(second.Code);
    }

    [Fact]
    public void ExistingInvite_Regenerating_OldCodeIsNoLongerAccepted()
    {
        // Given
        var invite = RegistrationInvite.Create(_time);
        var oldCode = invite.Code;
        _time.Advance(TimeSpan.FromDays(1));

        // When
        invite.Regenerate(_time);

        // Then
        invite.Code.ShouldNotBe(oldCode);
        invite.Accepts(oldCode).ShouldBeFalse();
        invite.Accepts(invite.Code).ShouldBeTrue();
        invite.CreatedAt.ShouldBe(_time.GetUtcNow());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong")]
    public void WrongOrMissingCode_Checking_IsNotAccepted(string? code)
    {
        // Given
        var invite = RegistrationInvite.Create(_time);

        // When
        var accepted = invite.Accepts(code);

        // Then
        accepted.ShouldBeFalse();
    }

    [Fact]
    public void CodeInOtherLetterCase_Checking_IsNotAccepted()
    {
        // Given
        var invite = RegistrationInvite.Create(_time);
        var upper = invite.Code.ToUpperInvariant();
        var otherCase = string.Equals(upper, invite.Code, StringComparison.Ordinal) ? invite.Code.ToLowerInvariant() : upper;

        // When
        var accepted = invite.Accepts(otherCase);

        // Then
        accepted.ShouldBeFalse();
    }
}
