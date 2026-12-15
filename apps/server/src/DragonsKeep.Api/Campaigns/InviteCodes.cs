using System.Security.Cryptography;
using DragonsKeep.Infrastructure.Campaigns;

namespace DragonsKeep.Api.Campaigns;

/// <summary>Génération des codes d'invitation (section 6.2 des instructions).</summary>
public static class InviteCodes
{
    // Sans caractères ambigus à l'oral ou à l'écrit (pas de I, L, O, 0, 1) : 31 caractères,
    // soit 31^8 ≈ 8,5 × 10^11 codes possibles.
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    /// <summary>
    /// Tirage cryptographique : un code ne se devine pas à partir des précédents.
    /// Pas de nouvel essai en cas de collision : l'index unique sur code protège la base.
    /// </summary>
    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, CampaignInvite.CodeLength);

    /// <summary>
    /// Met un code saisi sous sa forme stockée : majuscules, sans espaces ni tirets.
    /// « abcd 2345 » et « ABCD-2345 » désignent donc le même code.
    /// </summary>
    public static string Normalize(string input) =>
        string.Concat(input.Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();
}
