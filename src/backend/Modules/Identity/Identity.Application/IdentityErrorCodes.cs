namespace VyatStat.Identity.Application;

/// <summary>
/// Every error code of the module, <c>Identity.&lt;Area&gt;.&lt;Reason&gt;</c>. The codes are part of the API contract:
/// renaming one is a breaking change (API conventions). Codes shared by all modules are <c>CommonErrorCodes</c> in
/// <c>Kernel.Api</c>.
/// </summary>
/// <remarks>
/// Validation codes are items of the <c>errors</c> list of a <c>400</c> response; the other codes are the <c>code</c>
/// of the response with the status named next to them.
/// </remarks>
static class IdentityErrorCodes
{
    public static class Login
    {
        // Validation
        public const string Required = "Identity.Login.Required";
        public const string TooShort = "Identity.Login.TooShort";
        public const string TooLong = "Identity.Login.TooLong";
        public const string InvalidCharacters = "Identity.Login.InvalidCharacters";

        // 409
        public const string Taken = "Identity.Login.Taken";

        // CLI only, no endpoint returns it
        public const string NotFound = "Identity.Login.NotFound";
    }

    public static class Password
    {
        // Validation
        public const string Required = "Identity.Password.Required";
        public const string TooShort = "Identity.Password.TooShort";
        public const string TooLong = "Identity.Password.TooLong";
        public const string NoUppercase = "Identity.Password.NoUppercase";
        public const string NoDigit = "Identity.Password.NoDigit";
        public const string NoSpecialCharacter = "Identity.Password.NoSpecialCharacter";
        public const string CurrentInvalid = "Identity.Password.CurrentInvalid";
    }

    public static class Nickname
    {
        // Validation
        public const string Required = "Identity.Nickname.Required";
        public const string TooShort = "Identity.Nickname.TooShort";
        public const string TooLong = "Identity.Nickname.TooLong";
        public const string InvalidCharacters = "Identity.Nickname.InvalidCharacters";
        public const string ExtraSpaces = "Identity.Nickname.ExtraSpaces";

        // 403
        public const string NotGiven = "Identity.Nickname.NotGiven";
    }

    public static class Email
    {
        // Validation
        public const string TooLong = "Identity.Email.TooLong";
        public const string Invalid = "Identity.Email.Invalid";
    }

    public static class Registration
    {
        // 403
        public const string InviteInvalid = "Identity.Registration.InviteInvalid";
    }

    public static class Session
    {
        // 401
        public const string InvalidCredentials = "Identity.Session.InvalidCredentials";
    }

    public static class Invite
    {
        // CLI only, no endpoint returns it
        public const string NotGenerated = "Identity.Invite.NotGenerated";
    }
}
