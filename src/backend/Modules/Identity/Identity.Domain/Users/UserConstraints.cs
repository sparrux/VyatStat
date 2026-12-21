namespace VyatStat.Identity.Domain.Users;

/// <summary>
/// Limits of the user's data (USE_CASES, "Регистрация на сайте по ссылке-приглашению"): the validators and the EF
/// configuration use the same values.
/// </summary>
public static class UserConstraints
{
    public const int LoginMinLength = 6;
    public const int LoginMaxLength = 64;

    public const int PasswordMinLength = 6;
    public const int PasswordMaxLength = 64;

    public const int NicknameMinLength = 2;
    public const int NicknameMaxLength = 24;

    // The length limit of IdentityUser.Email in the default Identity model.
    public const int EmailMaxLength = 256;

    /// <summary>Failed logins in a row that lock the user out for <see cref="LockoutDuration"/>.</summary>
    public const int MaxFailedLogins = 5;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(30);

    /// <summary>Latin letters, digits, <c>_</c>, <c>.</c> and <c>-</c>.</summary>
    public const string LoginAllowedCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_.-";

    /// <summary>Russian and Latin letters, digits, space, <c>_</c>, <c>.</c> and <c>-</c>.</summary>
    public const string NicknameAllowedCharacters =
        LoginAllowedCharacters + "абвгдеёжзийклмнопрстуфхцчшщъыьэюяАБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ ";
}
