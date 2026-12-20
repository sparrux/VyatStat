# ADR-012. Minimal API как тонкая обёртка над CQRS

**Статус:** Принято (2026-12-19)

**Обновление (2026-12-19).** Описан способ настройки обёртки (раздел «Устройство обёртки»). Контракт HTTP — в [соглашениях API](../../api/conventions.md).

**Решение.** HTTP-эндпоинты — Minimal API, сгруппированные по модулям. Эндпоинт только принимает запрос, вызывает команду или запрос CQRS и преобразует `ErrorOr` в HTTP-ответ. Бизнес-логики в эндпоинтах нет.

## Устройство обёртки

1. **Корневая группа в хосте.** Хост `Api` создаёт группу `/api` и вешает на неё общее для всех эндпоинтов: обязательную аутентификацию, фильтр antiforgery (ADR-021) и обработку `ProblemDetails`. Затем подключает модули по одному вызову на модуль:

   ```csharp
   var api = app.MapGroup("/api")
       .RequireAuthorization()
       .AddEndpointFilter<AntiforgeryFilter>();

   api.MapIdentityEndpoints();
   api.MapEventsEndpoints();
   ```

2. **Группа модуля.** Проект `<Module>.Api` открывает один метод расширения `Map<Module>Endpoints()`. Он создаёт группу с префиксом ресурса и тегом OpenAPI модуля и явно перечисляет эндпоинты. Сканирования сборок рефлексией нет: список эндпоинтов виден в одном месте.

   ```csharp
   public static class EventsEndpoints
   {
       public static IEndpointRouteBuilder MapEventsEndpoints(this IEndpointRouteBuilder api)
       {
           var events = api.MapGroup("/events").WithTags("Events");

           CreateEventEndpoint.Map(events);
           PublishEventEndpoint.Map(events);
           // ...

           return api;
       }
   }
   ```

3. **Один файл на эндпоинт.** Эндпоинт — статический класс с методом `Map` и обработчиком. Папки в `<Module>.Api` повторяют папки фич в `<Module>.Application`: эндпоинт `Events/PublishEvent/PublishEventEndpoint.cs` вызывает команду `Events/PublishEvent/PublishEventCommand.cs`.

   ```csharp
   public static class PublishEventEndpoint
   {
       public static void Map(RouteGroupBuilder events) =>
           events.MapPost("/{eventId:guid}/publish", Handle)
               .WithName("PublishEvent")
               .WithSummary("Опубликовать мероприятие");

       static async Task<Results<NoContent, ProblemHttpResult>> Handle(
           Guid eventId,
           ICommandHandler<PublishEventCommand> handler,
           CancellationToken cancellationToken)
       {
           var result = await handler.Handle(new PublishEventCommand(eventId), cancellationToken);
           return result.ToNoContent();
       }
   }
   ```

4. **Что делает обработчик эндпоинта.** Связывает параметры маршрута, запроса и тела, собирает из них команду или запрос, вызывает обработчик CQRS (с pipeline, ADR-010) и преобразует результат. Не делает: проверок прав, валидации, обращений к `DbContext`, чтения `HttpContext` ради текущего пользователя. Валидация — шаг pipeline (FluentValidation), текущий пользователь — сервис `ICurrentUser` из Kernel, права проверяет обработчик команды или домен.
5. **`ErrorOr → IResult`.** Методы расширения в Kernel (`ToOk()`, `ToCreated(location)`, `ToNoContent()`, `ToProblem()`) преобразуют `ErrorOr` в типизированные результаты (`TypedResults`) по таблице статусов из [соглашений API](../../api/conventions.md#ошибки). Эндпоинты не формируют `ProblemDetails` вручную.
6. **Где лежит хелпер.** Хелперу нужен ASP.NET Core, а `Kernel.Application` от веба не зависит. Поэтому в Kernel появляется проект `Kernel.Api`: преобразование `ErrorOr`, `ProblemDetails` с кодом для каждого ответа об ошибке, глобальный обработчик исключений, формат JSON, `AntiforgeryFilter`, общие типы ответов (`PagedResponse<T>`). Хост подключает его двумя вызовами: `builder.Services.AddKernelApi()` и `app.UseKernelApi()`. На него ссылаются хост и проекты `<Module>.Api`.
7. **Контракт запросов и ответов.** Тело запроса — `record` в файле эндпоинта (`CreateEventRequest`), эндпоинт переводит его в команду. Ответ — модель чтения, которую возвращает запрос CQRS из `<Module>.Application`. Отдельный DTO для ответа заводится, только если форма ответа отличается от модели чтения.
8. **Метаданные OpenAPI.** У каждого эндпоинта есть `WithName` — уникальное имя операции в PascalCase, из него генерируется имя метода клиента. Возвращаемый тип — `Results<...>` из `TypedResults`, чтобы ответы попали в контракт без ручных `Produces`. `WithSummary` — краткое описание на русском.

**Последствия.** Слой API тонкий и однотипный. Из эндпоинтов генерируется OpenAPI-контракт для клиентов. Новый эндпоинт — новый файл и одна строка в `Map<Module>Endpoints()`. ArchitectureTests проверяют, что `<Module>.Api` не ссылается на `<Module>.Infrastructure`. В Kernel добавлен проект `Kernel.Api` (см. [структуру репозитория](../../development/repository-structure.md)).
