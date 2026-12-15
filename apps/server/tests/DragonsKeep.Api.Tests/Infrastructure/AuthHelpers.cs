using System.Net.Http.Headers;
using System.Net.Http.Json;
using DragonsKeep.Api.Account;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace DragonsKeep.Api.Tests.Infrastructure;

/// <summary>Raccourcis pour inscrire et connecter des utilisateurs de test.</summary>
internal static class AuthHelpers
{
    public const string Password = "correct-horse-battery";

    // Domaine réservé .test (RFC 2606) ; le GUID rend chaque email unique dans la base partagée.
    public static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.test";

    public static Task<HttpResponseMessage> RegisterAsync(
        this HttpClient client,
        string email,
        string password = Password,
        string displayName = "Test User") =>
        client.PostAsJsonAsync("/api/auth/register", new { email, password, displayName });

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    public static async Task<AccessTokenResponse> ReadTokensAsync(this HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<AccessTokenResponse>();
        return tokens ?? throw new InvalidOperationException("Empty token response.");
    }

    public static void UseAccessToken(this HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    /// <summary>Crée un compte, se connecte, et renvoie un client qui envoie le jeton d'accès.</summary>
    public static async Task<SignedInUser> CreateSignedInUserAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();
        (await client.RegisterAsync(email)).EnsureSuccessStatusCode();
        var tokens = await (await client.LoginAsync(email)).ReadTokensAsync();
        client.UseAccessToken(tokens.AccessToken);
        var account = await client.GetFromJsonAsync<AccountResponse>("/api/account");
        return new SignedInUser(account!.Id, client, email, tokens);
    }

    /// <summary>Supprime le compte de l'utilisateur (DELETE /api/account, avec son mot de passe).</summary>
    public static async Task DeleteAccountAsync(this SignedInUser user)
    {
        // HttpClient n'a pas de raccourci « DeleteAsJsonAsync » : on construit la requête avec son corps.
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/account")
        {
            Content = JsonContent.Create(new { currentPassword = Password }),
        };
        (await user.Client.SendAsync(request)).EnsureSuccessStatusCode();
    }
}

internal sealed record SignedInUser(Guid Id, HttpClient Client, string Email, AccessTokenResponse Tokens);
