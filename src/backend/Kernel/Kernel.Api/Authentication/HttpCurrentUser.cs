using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using VyatStat.Kernel.Application;

namespace VyatStat.Kernel.Api.Authentication;

// Endpoints require a session by default (ADR-012), so an anonymous request here is a programming error.
sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new InvalidOperationException("The current request has no signed-in user.");
}
