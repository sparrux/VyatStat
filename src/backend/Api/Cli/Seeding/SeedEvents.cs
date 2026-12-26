using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Application.Features.Events.Commands.CancelEvent;
using VyatStat.Events.Application.Features.Events.Commands.CreateEvent;
using VyatStat.Events.Application.Features.Events.Commands.PublishEvent;
using VyatStat.Events.Application.Features.Members.Commands.AddMember;
using VyatStat.Events.Application.Features.Members.Commands.AssignRoles;
using VyatStat.Events.Application.Features.Registrations.Commands.CloseRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.OpenRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.RejectRegistration;
using VyatStat.Events.Application.Features.Registrations.Commands.SubmitRegistration;
using VyatStat.Events.Application.Features.Roles.Commands.CreateRole;
using VyatStat.Events.Application.Features.Roles.Queries.GetRoles;
using VyatStat.Events.Domain.Events;
using VyatStat.Kernel.Application.Pagination;

namespace VyatStat.Api.Cli.Seeding;

/// <summary>Creates the made-up events by the same commands as the site does.</summary>
sealed class SeedEvents(SeedSender sender, SeedClock clock, SeedUsers users)
{
    public const string TimeZoneId = "Europe/Moscow";

    const int YearsBack = 3;
    const int MonthsAhead = 6;

    // Enough for the longest list of members between the creation of an event and its start
    static readonly TimeSpan _preparation = TimeSpan.FromDays(25);
    static readonly TimeSpan _step = TimeSpan.FromHours(6);

    public async Task Create()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        var today = TimeZoneInfo.ConvertTime(SeedClock.RealNow, timeZone).Date;

        foreach (var item in EventsAround(today).Concat(PastAndFuture(today)))
        {
            await Create(item);
        }
    }

    // Everything that is possible is done with the draft. Once an event of the past is published, the job of a running
    // API may complete it at any moment.
    async Task Create(SeedEvent item)
    {
        var startsAt = new DateTimeOffset(
            item.StartsAt,
            TimeZoneInfo.FindSystemTimeZoneById(item.TimeZoneId).GetUtcOffset(item.StartsAt)).ToUniversalTime();
        var now = SeedClock.RealNow;
        clock.Set((startsAt < now ? startsAt : now) - _preparation);

        var creator = item.User == MainUser.Creator ? users.Main : users.Organizer;
        var id = await sender.Create(
            new CreateEventCommand(
                item.Name,
                item.Description,
                new LocalSchedule(item.StartsAt, item.EndsAt, item.TimeZoneId),
                item.IsPrivate ? EventPrivacy.Private : EventPrivacy.Public,
                item.RegistrationPolicy),
            creator);

        await AddMembers(item, id, creator);

        if (item.Outcome == SeedOutcome.Draft)
        {
            return;
        }

        clock.Advance(_step);
        await sender.Do(new PublishEventCommand(id), creator);
        await AddApplications(item, id, creator);

        if (item.Outcome == SeedOutcome.Cancelled)
        {
            clock.Advance(_step);
            await sender.Do(new CancelEventCommand(id), creator);
        }
    }

    async Task AddMembers(SeedEvent item, Guid id, Guid creator)
    {
        var roles = await sender.Get<GetRolesQuery, PagedResult<RoleSummary>>(
            new GetRolesQuery(id, Paging.DefaultPage, Paging.DefaultPageSize), creator);
        var organizer = roles.Items.Single(role => role.Kind == EventRoleKind.Organizer).Id;

        Guid? deputy = null;
        Guid? cook = null;
        if (item.HasOwnRoles || item.User == MainUser.Deputy)
        {
            deputy = await sender.Create(
                new CreateRoleCommand(
                    id, "Заместитель", new EventPermissions { CanEditInfo = true, CanManageRoles = true }),
                creator);
            cook = await sender.Create(new CreateRoleCommand(id, "Повар", EventPermissions.None), creator);
        }

        if (item.User is MainUser.Organizer or MainUser.Deputy or MainUser.Participant)
        {
            await AddMember(users.Main, item.User switch
            {
                MainUser.Organizer => organizer,
                MainUser.Deputy => deputy,
                _ => null,
            });
        }

        foreach (var (index, user) in users.Others.Take(item.Members).Index())
        {
            await AddMember(user, index switch
            {
                1 => organizer,
                3 => deputy,
                5 => cook,
                _ => null,
            });
        }

        async Task AddMember(Guid userId, Guid? roleId)
        {
            clock.Advance(_step);
            var member = await sender.Create(new AddMemberCommand(id, userId), creator);
            if (roleId is { } role)
            {
                await sender.Do(new AssignRolesCommand(id, member, [role]), creator);
            }
        }
    }

    async Task AddApplications(SeedEvent item, Guid id, Guid creator)
    {
        var mainApplies = item.User is MainUser.Applicant or MainUser.Rejected;
        if (!item.RegistrationIsOpen && !mainApplies && item.Applicants == 0)
        {
            return;
        }

        await sender.Do(new OpenRegistrationCommand(id), creator);

        foreach (var user in users.Others.Skip(item.Members).Take(item.Applicants))
        {
            clock.Advance(_step);
            await sender.Create(new SubmitRegistrationCommand(id), user);
        }

        if (mainApplies)
        {
            clock.Advance(_step);
            var registration = await sender.Create(new SubmitRegistrationCommand(id), users.Main);
            if (item.User == MainUser.Rejected)
            {
                clock.Advance(_step);
                await sender.Do(new RejectRegistrationCommand(id, registration), creator);
            }
        }

        if (!item.RegistrationIsOpen)
        {
            await sender.Do(new CloseRegistrationCommand(id), creator);
        }
    }

    /// <summary>The events around the current day show every state of the main button.</summary>
    static IEnumerable<SeedEvent> EventsAround(DateTime today)
    {
        DateTime At(int day, int hour) => today.AddDays(day).AddHours(hour);

        yield return new("Лесной лагерь", At(-1, 9), At(2, 18))
        {
            User = MainUser.Organizer,
            Members = 27,
            HasOwnRoles = true,
            Description =
                "Учимся ставить лагерь, готовить на костре и ориентироваться по карте и компасу.\n\n"
                + "Что взять с собой: https://example.com/snaryazhenie.",
        };
        yield return new("Занятие по топографии", At(1, 10), At(1, 17)) { RegistrationIsOpen = true, Members = 5 };
        yield return new("Скалодром", At(1, 12), At(1, 15)) { User = MainUser.Deputy, IsPrivate = true, Members = 4 };
        yield return new("Собрание организаторов", At(1, 13), At(1, 14)) { User = MainUser.Creator, IsPrivate = true };
        yield return new("Первая помощь: практика", At(3, 10), At(3, 16))
        {
            User = MainUser.Applicant,
            RegistrationIsOpen = true,
        };
        yield return new("Зимний поход", At(5, 9), At(7, 18))
        {
            User = MainUser.Participant,
            RegistrationIsOpen = true,
            Members = 8,
            TimeZoneId = "Asia/Yekaterinburg",
            Description = "Двухдневный маршрут на лыжах с ночёвкой в палатках.",
        };
        yield return new("Соревнования по ориентированию", At(8, 10), At(8, 15))
        {
            RegistrationIsOpen = true,
            RegistrationPolicy = EventRegistrationPolicy.Auto,
            Members = 12,
        };
        yield return new("Ледолазание", At(9, 10), At(10, 18))
        {
            User = MainUser.Applicant,
            Outcome = SeedOutcome.Cancelled,
        };
        yield return new("Техника вязки узлов", At(11, 18), At(11, 20))
        {
            User = MainUser.Rejected,
            RegistrationIsOpen = true,
        };
        yield return new("Весенний лагерь", At(12, 9), At(15, 18))
        {
            User = MainUser.Creator,
            Outcome = SeedOutcome.Draft,
        };
        yield return new("День снаряжения", At(13, 10), At(13, 14));
        yield return new("Большой сплав", At(14, 9), At(16, 18))
        {
            User = MainUser.Creator,
            RegistrationIsOpen = true,
            Members = 45,
            Applicants = 4,
            HasOwnRoles = true,
        };
        yield return new("Осенний слёт", At(-4, 9), At(-3, 18))
        {
            User = MainUser.Creator,
            Outcome = SeedOutcome.Draft,
        };
    }

    /// <summary>One to three events a month, so the timeline has something on every scale.</summary>
    static IEnumerable<SeedEvent> PastAndFuture(DateTime today)
    {
        (string Name, int Hour, TimeSpan Duration)[] kinds =
        [
            ("Вечерняя тренировка", 18, TimeSpan.FromHours(2)),
            ("Кросс на 10 км", 10, TimeSpan.FromHours(6)),
            ("Выезд на скалы", 9, TimeSpan.FromHours(33)),
            ("Общая физподготовка", 18, TimeSpan.FromHours(3)),
            ("Поход выходного дня", 9, TimeSpan.FromHours(57)),
            ("Горный лагерь", 8, TimeSpan.FromHours(6 * 24 + 10)),
            ("Полевые учения", 9, TimeSpan.FromHours(33)),
        ];
        var month = new DateTime(today.Year, today.Month, 1).AddMonths(-12 * YearsBack);
        var last = today.AddMonths(MonthsAhead);

        for (var number = 0; month < last; month = month.AddMonths(1))
        {
            for (var left = 1 + month.Month % 3; left > 0; left--, number++)
            {
                var (name, hour, duration) = kinds[number % kinds.Length];
                // 11 has no common divisors with 28, so the days do not repeat one after another
                var startsAt = month.AddDays(number * 11 % 28).AddHours(hour);
                var endsAt = startsAt + duration;

                // The days around the current one belong to the events written by hand
                if (endsAt > today.AddDays(-6) && startsAt < today.AddDays(18))
                {
                    continue;
                }

                yield return new SeedEvent(name, startsAt, endsAt)
                {
                    User = number % 2 == 0 ? MainUser.Participant : MainUser.Guest,
                    Members = number % 5,
                    IsPrivate = number % 8 == 0,
                    Outcome = number % 13 == 0 ? SeedOutcome.Cancelled : SeedOutcome.Published,
                };
            }
        }
    }
}
