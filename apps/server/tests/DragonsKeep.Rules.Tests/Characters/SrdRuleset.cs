using DragonsKeep.Rules.Characters;
using DragonsKeep.SrdImport;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// Le vrai contenu du SRD 5.2.1 (data/ du dépôt), converti et vérifié par l'importeur, lu une fois pour tous les tests.
/// Les personnages de référence sont ainsi calculés sur les données que l'API servira, pas sur des copies.
/// </summary>
internal static class SrdRuleset
{
    private static readonly Lazy<Ruleset> _value = new(Load);

    public static Ruleset Value => _value.Value;

    private static Ruleset Load()
    {
        var content = SrdImporter.ReadContent(SrdImportSource.FindInRepository(AppContext.BaseDirectory), Guid.Empty);
        return new Ruleset
        {
            Species = Ruleset.BySlug(content.Species.Select(e => e.Data)),
            Backgrounds = Ruleset.BySlug(content.Backgrounds.Select(e => e.Data)),
            Classes = Ruleset.BySlug(content.Classes.Select(e => e.Data)),
            Feats = Ruleset.BySlug(content.Feats.Select(e => e.Data)),
            Spells = Ruleset.BySlug(content.Spells.Select(e => e.Data)),
            Items = Ruleset.BySlug(content.Items.Select(e => e.Data)),
            Skills = Ruleset.BySlug(content.Skills.Select(e => e.Data)),
            Languages = Ruleset.BySlug(content.Languages.Select(e => e.Data)),
        };
    }
}
