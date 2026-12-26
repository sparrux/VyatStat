using System.Globalization;
using ErrorOr;
using VyatStat.Identity.Application.Features.Invites.Commands.GenerateInviteCode;
using VyatStat.Identity.Application.Features.Invites.Queries.GetInviteCode;
using VyatStat.Identity.Application.Features.Users.Commands.RegisterUser;
using VyatStat.Identity.Application.Features.Users.Commands.UpdateCurrentUser;

namespace VyatStat.Api.Cli.Seeding;

/// <summary>The made-up users.</summary>
/// <param name="Main">The user whose view of the events shows every state of the main button.</param>
/// <param name="Organizer">The creator of the events where the main user is not the creator.</param>
/// <param name="Others">The members and the applicants.</param>
sealed record SeedUsers(Guid Main, Guid Organizer, IReadOnlyList<Guid> Others)
{
    public const string MainLogin = "sever.k";
    public const string OrganizerLogin = "lisa.v";
    public const string Password = "Secret-1";

    static readonly string[] _otherNicknames =
    [
        "Барс", "Вереск", "Сокол", "Мята", "Гром", "Ёжик", "Волна", "Компас", "Рысь", "Туман", "Костёр", "Ива",
        "Беркут", "Снежинка", "Гранит", "Искра", "Филин", "Клён", "Ветер", "Росомаха", "Кедр", "Тайга", "Выдра",
        "Штурман", "Рябина", "Полоз", "Метель", "Ястреб", "Брусника", "Утёс", "Чайка", "Лось", "Зарница", "Карабин",
        "Синица", "Байкал", "Пихта", "Стриж", "Радуга", "Дозор", "Куница", "Лавина", "Ольха", "Ворон", "Морошка",
        "Шторм", "Белка", "Азимут", "Осока", "Глухарь", "Пурга", "Кремень",
    ];

    /// <returns>The users, or a conflict if they are already in the database.</returns>
    public static async Task<ErrorOr<SeedUsers>> Create(SeedSender sender)
    {
        // The link that has already been given to somebody stays valid
        var code = await sender.Send<GetInviteCodeQuery, string>(new GetInviteCodeQuery());
        if (code.IsError)
        {
            code = await sender.Send<GenerateInviteCodeCommand, string>(new GenerateInviteCodeCommand());
        }

        if (code.IsError)
        {
            return code.Errors;
        }

        var main = await Register(sender, code.Value, MainLogin, "Север");
        if (main.IsError)
        {
            return main.Errors;
        }

        var organizer = await Register(sender, code.Value, OrganizerLogin, "Лиса");
        if (organizer.IsError)
        {
            return organizer.Errors;
        }

        var others = new List<Guid>();
        foreach (var (index, nickname) in _otherNicknames.Index())
        {
            var login = string.Create(CultureInfo.InvariantCulture, $"member.{index + 1:00}");
            var other = await Register(sender, code.Value, login, nickname);
            if (other.IsError)
            {
                return other.Errors;
            }

            others.Add(other.Value);
        }

        return new SeedUsers(main.Value, organizer.Value, others);
    }

    static async Task<ErrorOr<Guid>> Register(SeedSender sender, string code, string login, string nickname)
    {
        var id = await sender.Send<RegisterUserCommand, Guid>(new RegisterUserCommand(code, login, Password, null));
        if (!id.IsError)
        {
            await sender.Do(new UpdateCurrentUserCommand(nickname), id.Value);
        }

        return id;
    }
}
