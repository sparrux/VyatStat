using System.Net;
using System.Net.Http.Json;

namespace VyatStat.FunctionalTests.Identity;

// A class of its own: its host has a new database, where nobody has generated an invite code.
public sealed class RegistrationWithoutInviteTests(DevelopmentApiFactory api) : IClassFixture<DevelopmentApiFactory>
{
    [Fact]
    public async Task NoGeneratedInvite_Registering_ReturnsInviteInvalid()
    {
        // Given
        using var client = await api.CreateCsrfClient();
        var form = IdentityApi.RegistrationForm("any-code", IdentityApi.NewLogin());

        // When
        using var response = await client.PostAsJsonAsync(
            IdentityApi.Register, form, TestContext.Current.CancellationToken);

        // Then
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCode()).ShouldBe("Identity.Registration.InviteInvalid");
        (await client.StatusOfMe()).ShouldBe(HttpStatusCode.Unauthorized);
    }
}
