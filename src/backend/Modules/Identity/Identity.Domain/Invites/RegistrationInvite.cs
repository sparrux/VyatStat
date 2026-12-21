using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using VyatStat.Kernel.Domain;

namespace VyatStat.Identity.Domain.Invites;

/// <summary>
/// The registration invite of the project: the code in the invite link. There is one invite; generating a new code
/// replaces the old one, and the old links stop working (USE_CASES, "Регистрация на сайте по ссылке-приглашению").
/// </summary>
public sealed class RegistrationInvite : AggregateRoot
{
    /// <summary>Length of a generated code: 32 random bytes in base64url without padding.</summary>
    public const int CodeLength = 43;

    const int CodeBytes = 32;

    RegistrationInvite(string code, DateTimeOffset createdAt)
    {
        Code = code;
        CreatedAt = createdAt;
    }

    /// <summary>The code, a cryptographically random URL-safe string.</summary>
    public string Code { get; private set; }

    /// <summary>When the current code was generated, in UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Creates the invite with a new code.</summary>
    /// <param name="timeProvider">The source of the current time.</param>
    /// <returns>The invite.</returns>
    public static RegistrationInvite Create(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return new RegistrationInvite(NewCode(), timeProvider.GetUtcNow());
    }

    /// <summary>Replaces the code with a new one: links with the old code stop working.</summary>
    /// <param name="timeProvider">The source of the current time.</param>
    public void Regenerate(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        Code = NewCode();
        CreatedAt = timeProvider.GetUtcNow();
    }

    /// <summary>Returns whether <paramref name="code"/> is the current code.</summary>
    /// <remarks>The comparison takes the same time wherever the codes differ, so the code cannot be guessed by timing.</remarks>
    /// <param name="code">The code from the invite link; may be empty.</param>
    /// <returns><see langword="true"/> if the code matches.</returns>
    public bool Accepts(string? code) =>
        code is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code), Encoding.UTF8.GetBytes(Code));

    static string NewCode() =>
        Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(CodeBytes));
}
