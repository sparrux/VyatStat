using System.Text.Json.Serialization;

namespace VyatStat.Events.Api.Endpoints.Members.Requests;

/// <summary>The roles of a member.</summary>
/// <param name="RoleIds">All roles the member must have, at least one.</param>
public sealed record AssignRolesRequest([property: JsonRequired] IReadOnlyList<Guid> RoleIds);
