using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Account;
using DragonsKeep.Api.Auth;
using DragonsKeep.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace DragonsKeep.Api.Tests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class AuthEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_ThenLogin_ThenGetAccount_ReturnsProfile()
    {
        var email = AuthHelpers.UniqueEmail();

        var register = await _client.RegisterAsync(email, displayName: "  Elminster  ");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var tokens = await (await _client.LoginAsync(email)).ReadTokensAsync();
        Assert.Equal("Bearer", tokens.TokenType);
        Assert.False(string.IsNullOrEmpty(tokens.RefreshToken));

        _client.UseAccessToken(tokens.AccessToken);
        var account = await _client.GetFromJsonAsync<AccountResponse>("/api/account");
        Assert.NotNull(account);
        Assert.Equal(email, account.Email);
        Assert.Equal("Elminster", account.DisplayName);
        Assert.Equal(7, account.Id.Version);
    }

    [Fact]
    public async Task Register_WithTakenEmail_ReturnsValidationProblem()
    {
        var email = AuthHelpers.UniqueEmail();
        (await _client.RegisterAsync(email)).EnsureSuccessStatusCode();

        // Même email, casse différente : Identity compare les emails normalisés.
        var response = await _client.RegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("DuplicateEmail", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Register_WithShortPassword_ReturnsValidationProblem()
    {
        var response = await _client.RegisterAsync(AuthHelpers.UniqueEmail(), password: "short");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("PasswordTooShort", problem!.Errors.Keys);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("A display name that is much too long to be accepted by the server")]
    public async Task Register_WithInvalidDisplayName_ReturnsValidationProblem(string displayName)
    {
        var response = await _client.RegisterAsync(AuthHelpers.UniqueEmail(), displayName: displayName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("displayName", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Register_WithMissingField_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { email = AuthHelpers.UniqueEmail(), password = AuthHelpers.Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrUnknownEmail_ReturnsSame401()
    {
        var email = AuthHelpers.UniqueEmail();
        (await _client.RegisterAsync(email)).EnsureSuccessStatusCode();

        var wrongPassword = await _client.LoginAsync(email, "wrong-password");
        var unknownEmail = await _client.LoginAsync(AuthHelpers.UniqueEmail());

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        // Corps identiques : la réponse ne révèle pas si l'email existe.
        var wrongPasswordProblem = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var unknownEmailProblem = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(unknownEmailProblem!.Title, wrongPasswordProblem!.Title);
        Assert.Equal(unknownEmailProblem.Detail, wrongPasswordProblem.Detail);
    }

    [Fact]
    public async Task Login_AfterTooManyFailures_IsLockedOutEvenWithCorrectPassword()
    {
        var email = AuthHelpers.UniqueEmail();
        (await _client.RegisterAsync(email)).EnsureSuccessStatusCode();

        for (var attempt = 0; attempt < AuthSetup.MaxFailedSignInAttempts; attempt++)
        {
            await _client.LoginAsync(email, "wrong-password");
        }

        var response = await _client.LoginAsync(email);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        // Le verrouillage n'est pas annoncé : même message qu'un mauvais mot de passe.
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Invalid email or password.", problem!.Title);
    }

    [Fact]
    public async Task Refresh_WithValidRefreshToken_ReturnsWorkingTokens()
    {
        var user = await factory.CreateSignedInUserAsync();

        var tokens = await (await _client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = user.Tokens.RefreshToken })).ReadTokensAsync();

        _client.UseAccessToken(tokens.AccessToken);
        var response = await _client.GetAsync("/api/account");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithInvalidRefreshToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = "not-a-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAccount_WithoutToken_Returns401ProblemDetails()
    {
        var response = await _client.GetAsync("/api/account");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
