namespace VyatStat.Kernel.Api.Responses;

/// <summary>
/// Body of a <c>201 Created</c> response: the id of the created resource (API conventions).
/// </summary>
/// <param name="Id">The id of the created resource.</param>
public sealed record CreatedResponse(Guid Id);
