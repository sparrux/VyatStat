using System.Security.Cryptography;

namespace VyatStat.Identity.Application.Features.Users.Commands.ResetPassword;

/// <summary>Random passwords that meet the password rules (USE_CASES) and are easy to read out and retype.</summary>
static class PasswordGenerator
{
    public const int Length = 16;

    // Without the characters that look alike: 0 and O, 1, I and l.
    const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    const string Lowercase = "abcdefghijkmnopqrstuvwxyz";
    const string Digits = "23456789";
    const string Special = "-_!?";

    public static string Generate()
    {
        // One of each required kind, the rest are letters and digits
        char[] password =
        [
            .. RandomNumberGenerator.GetItems<char>(Uppercase, 1),
            .. RandomNumberGenerator.GetItems<char>(Digits, 1),
            .. RandomNumberGenerator.GetItems<char>(Special, 1),
            .. RandomNumberGenerator.GetItems<char>(Uppercase + Lowercase + Digits, Length - 3),
        ];

        RandomNumberGenerator.Shuffle<char>(password);
        return new string(password);
    }
}
