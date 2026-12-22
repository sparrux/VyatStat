using System.Text.Json.Serialization;

namespace VyatStat.Events.Api.Endpoints.Members.Requests;

/// <summary>The user to add to an event.</summary>
/// <param name="UserId">The user id from the user search.</param>
public sealed record AddMemberRequest([property: JsonRequired] Guid UserId);
