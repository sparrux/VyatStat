using System.Text.Json;
using ErrorOr;
using VyatStat.Kernel.Api.Responses;
using VyatStat.Kernel.Application.Pipeline;

namespace VyatStat.UnitTests.Kernel.Api;

public sealed class ErrorOrResultExtensionsTests : IDisposable
{
    readonly ApiTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact]
    public async Task Value_ConvertingToOk_Returns200WithValue()
    {
        ErrorOr<Note> result = new Note("Hike");

        var response = await _host.ExecuteAsync(result.ToOk().Result);

        response.Status.ShouldBe(200);
        response.Json.GetProperty("title").GetString().ShouldBe("Hike");
    }

    [Fact]
    public async Task Id_ConvertingToCreated_Returns201WithLocationAndId()
    {
        var id = Guid.CreateVersion7();
        ErrorOr<Guid> result = id;

        var response = await _host.ExecuteAsync(result.ToCreated(created => $"/api/notes/{created}").Result);

        response.Status.ShouldBe(201);
        response.Location.ShouldBe($"/api/notes/{id}");
        response.Json.GetProperty("id").GetGuid().ShouldBe(id);
    }

    [Fact]
    public async Task Success_ConvertingToNoContent_Returns204WithoutBody()
    {
        ErrorOr<Success> result = Result.Success;

        var response = await _host.ExecuteAsync(result.ToNoContent().Result);

        response.Status.ShouldBe(204);
        response.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task ErrorResult_ConvertingToOk_ReturnsProblem()
    {
        ErrorOr<Note> result = Error.NotFound("Notes.Note.NotFound", "Note not found.");

        var response = await _host.ExecuteAsync(result.ToOk().Result);

        response.Status.ShouldBe(404);
        response.ContentType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task ValidationErrors_ConvertingToProblem_Returns400WithEveryError()
    {
        List<Error> errors =
        [
            Error.Validation("Identity.Login.TooShort", "Too short.", Metadata(("field", "login"), ("minLength", 6))),
            Error.Validation("Events.Schedule.EndsBeforeStart", "Ends before start."),
        ];

        var response = await _host.ExecuteAsync(errors.ToProblem());

        response.Status.ShouldBe(400);
        response.ContentType.ShouldBe("application/problem+json");
        var json = response.Json;
        json.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.Validation);
        var items = json.GetProperty("errors").EnumerateArray().ToList();
        items.Count.ShouldBe(2);
        items[0].GetProperty("field").GetString().ShouldBe("login");
        items[0].GetProperty("code").GetString().ShouldBe("Identity.Login.TooShort");
        items[0].GetProperty("params").GetProperty("minLength").GetInt32().ShouldBe(6);
        items[0].GetProperty("params").TryGetProperty(ErrorMetadataKeys.Field, out _).ShouldBeFalse();
        items[1].GetProperty("field").GetString().ShouldBe(string.Empty);
        items[1].GetProperty("params").EnumerateObject().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    public async Task ModuleError_ConvertingToProblem_ReturnsStatusCodeAndParams(ErrorType type, int status)
    {
        var error = Error.Custom((int)type, "Notes.Note.Locked", "Note is locked.", Metadata(("count", 3)));

        var response = await _host.ExecuteAsync(new List<Error> { error }.ToProblem());

        response.Status.ShouldBe(status);
        var json = response.Json;
        json.GetProperty("status").GetInt32().ShouldBe(status);
        json.GetProperty("code").GetString().ShouldBe("Notes.Note.Locked");
        json.GetProperty("params").GetProperty("count").GetInt32().ShouldBe(3);
        json.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task ModuleErrorWithoutMetadata_ConvertingToProblem_ParamsIsEmptyObject()
    {
        var error = Error.Conflict("Notes.Note.Locked", "Note is locked.");

        var response = await _host.ExecuteAsync(new List<Error> { error }.ToProblem());

        response.Json.GetProperty("params").ValueKind.ShouldBe(JsonValueKind.Object);
        response.Json.GetProperty("params").EnumerateObject().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ErrorType.Failure)]
    [InlineData(ErrorType.Unexpected)]
    [InlineData((ErrorType)42)]
    public async Task UnexpectedError_ConvertingToProblem_Returns500WithoutDetails(ErrorType type)
    {
        var error = Error.Custom(
            (int)type,
            "Notes.Storage.Down",
            "Connection string is wrong.",
            Metadata(("host", "notes-db.internal")));

        var response = await _host.ExecuteAsync(new List<Error> { error }.ToProblem());

        response.Status.ShouldBe(500);
        response.Json.GetProperty("code").GetString().ShouldBe(CommonErrorCodes.Unexpected);
        response.Json.TryGetProperty("params", out _).ShouldBeFalse();
        response.Body.ShouldNotContain("Notes.Storage.Down");
        response.Body.ShouldNotContain("Connection string");
        response.Body.ShouldNotContain("notes-db.internal");
    }

    [Fact]
    public async Task ValidationAndOtherErrors_ConvertingToProblem_FirstNonValidationErrorWins()
    {
        List<Error> errors =
        [
            Error.Validation("Notes.Title.Empty", "Empty."),
            Error.NotFound("Notes.Note.NotFound", "Not found."),
            Error.Conflict("Notes.Note.Locked", "Locked."),
        ];

        var response = await _host.ExecuteAsync(errors.ToProblem());

        response.Status.ShouldBe(404);
        response.Json.GetProperty("code").GetString().ShouldBe("Notes.Note.NotFound");
    }

    [Fact]
    public async Task MomentInParams_ConvertingToProblem_IsWrittenInUtcWithZ()
    {
        var startsAt = new DateTimeOffset(2026, 12, 1, 18, 0, 0, TimeSpan.FromHours(3));
        var error = Error.Conflict("Events.Event.StartsInPast", "In the past.", Metadata(("startsAt", startsAt)));

        var response = await _host.ExecuteAsync(new List<Error> { error }.ToProblem());

        response.Json.GetProperty("params").GetProperty("startsAt").GetString().ShouldBe("2026-12-01T15:00:00Z");
    }

    [Fact]
    public void NoErrors_ConvertingToProblem_Throws()
    {
        Should.Throw<ArgumentException>(() => new List<Error>().ToProblem());
    }

    static Dictionary<string, object> Metadata(params (string Key, object Value)[] items) =>
        items.ToDictionary(item => item.Key, item => item.Value);

    sealed record Note(string Title);
}
