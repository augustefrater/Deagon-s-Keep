using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Account;
using DragonsKeep.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace DragonsKeep.Api.Tests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class AccountEndpointsTests(ApiFactory factory)
{
    private const string NewPassword = "another-long-password";

    private readonly HttpClient _anonymous = factory.CreateClient();

    [Fact]
    public async Task UpdateProfile_ChangesDisplayName()
    {
        var user = await factory.CreateSignedInUserAsync();

        var response = await user.Client.PatchAsJsonAsync("/api/account", new { displayName = "Mordenkainen" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var account = await user.Client.GetFromJsonAsync<AccountResponse>("/api/account");
        Assert.Equal("Mordenkainen", account!.DisplayName);
    }

    [Fact]
    public async Task ChangePassword_RevokesOldCredentialsAndReturnsNewTokens()
    {
        var user = await factory.CreateSignedInUserAsync();

        var response = await user.Client.PutAsJsonAsync(
            "/api/account/password",
            new { currentPassword = AuthHelpers.Password, newPassword = NewPassword });

        var newTokens = await response.ReadTokensAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.LoginAsync(user.Email)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _anonymous.LoginAsync(user.Email, NewPassword)).StatusCode);

        // L'ancien jeton de rafraîchissement est révoqué, le nouveau fonctionne.
        var oldRefresh = await _anonymous.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = user.Tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, oldRefresh.StatusCode);
        var newRefresh = await _anonymous.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = newTokens.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, newRefresh.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ReturnsValidationProblem()
    {
        var user = await factory.CreateSignedInUserAsync();

        var response = await user.Client.PutAsJsonAsync(
            "/api/account/password",
            new { currentPassword = "wrong-password", newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("currentPassword", problem!.Errors.Keys);
        Assert.Equal(HttpStatusCode.OK, (await _anonymous.LoginAsync(user.Email)).StatusCode);
    }

    [Fact]
    public async Task ChangeEmail_AllowsLoginWithNewEmailOnly()
    {
        var user = await factory.CreateSignedInUserAsync();
        var newEmail = AuthHelpers.UniqueEmail();

        var response = await user.Client.PutAsJsonAsync(
            "/api/account/email",
            new { newEmail, currentPassword = AuthHelpers.Password });

        var newTokens = await response.ReadTokensAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.LoginAsync(user.Email)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _anonymous.LoginAsync(newEmail)).StatusCode);

        user.Client.UseAccessToken(newTokens.AccessToken);
        var account = await user.Client.GetFromJsonAsync<AccountResponse>("/api/account");
        Assert.Equal(newEmail, account!.Email);
    }

    [Fact]
    public async Task ChangeEmail_ToTakenEmail_ReturnsValidationProblem()
    {
        var user = await factory.CreateSignedInUserAsync();
        var other = await factory.CreateSignedInUserAsync();

        var response = await user.Client.PutAsJsonAsync(
            "/api/account/email",
            new { newEmail = other.Email, currentPassword = AuthHelpers.Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("DuplicateEmail", problem!.Errors.Keys);
    }

    [Fact]
    public async Task DeleteAccount_WithWrongPassword_KeepsAccount()
    {
        var user = await factory.CreateSignedInUserAsync();

        var response = await user.Client.SendAsync(DeleteAccountRequest("wrong-password"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/account")).StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_RemovesAccountAndInvalidatesTokens()
    {
        var user = await factory.CreateSignedInUserAsync();

        var response = await user.Client.SendAsync(DeleteAccountRequest(AuthHelpers.Password));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymous.LoginAsync(user.Email)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.GetAsync("/api/account")).StatusCode);
        var refresh = await _anonymous.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = user.Tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    // HttpClient n'a pas de raccourci « DeleteAsJsonAsync » : on construit la requête avec son corps.
    private static HttpRequestMessage DeleteAccountRequest(string currentPassword) =>
        new(HttpMethod.Delete, "/api/account") { Content = JsonContent.Create(new { currentPassword }) };
}
