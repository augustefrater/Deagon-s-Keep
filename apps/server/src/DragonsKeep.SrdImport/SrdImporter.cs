using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.SrdImport.Content;
using DragonsKeep.SrdImport.Source;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.SrdImport;

/// <summary>Dossiers à importer : le snapshot de data/srd/ et les compléments de data/effects/.</summary>
public sealed record SrdImportSource(string SnapshotDirectory, string EffectsDirectory)
{
    /// <summary>Le snapshot versionné dans data/srd/ (voir son SOURCE.md).</summary>
    public const string SnapshotName = "open5e-srd-2024-50dbe59";

    /// <summary>Le snapshot et les compléments d'un dossier data/ (celui du dépôt, ou /app/data dans l'image).</summary>
    public static SrdImportSource FromDataDirectory(string dataDirectory) =>
        new(Path.Combine(dataDirectory, "srd", SnapshotName), Path.Combine(dataDirectory, "effects"));

    /// <summary>
    /// Le dossier data/ du dépôt, cherché en remontant depuis startDirectory : l'importeur lancé depuis
    /// apps/server et les tests lancés depuis leur dossier de sortie le retrouvent sans configuration.
    /// </summary>
    public static SrdImportSource FindInRepository(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var data = Path.Combine(directory.FullName, "data");
            if (Directory.Exists(Path.Combine(data, "srd", SnapshotName)))
            {
                return FromDataDirectory(data);
            }
        }

        throw new DirectoryNotFoundException($"data/srd/{SnapshotName} introuvable au-dessus de {startDirectory}.");
    }
}

/// <param name="RulesetVersionId">La version importée, ou celle qui avait déjà ce contenu.</param>
/// <param name="Created">false si ce contenu était déjà importé : rien n'a été écrit.</param>
public sealed record SrdImportResult(Guid RulesetVersionId, bool Created);

/// <summary>
/// Importe le contenu SRD dans le schéma rules, en une nouvelle version. Rejouable : un contenu déjà importé
/// (même checksum) n'est pas réimporté. Les migrations sont appliquées avant, par l'appelant.
/// </summary>
public sealed class SrdImporter(AppDbContext db, TimeProvider timeProvider)
{
    public const string Source = "srd-5.2.1";

    /// <summary>Mention exigée par CC BY 4.0, recopiée mot pour mot de la page « Legal Information » du SRD 5.2.1.</summary>
    public const string Attribution =
        "This work includes material from the System Reference Document 5.2.1 (“SRD 5.2.1”) by Wizards of the Coast LLC, "
        + "available at https://www.dndbeyond.com/srd. The SRD 5.2.1 is licensed under the Creative Commons Attribution 4.0 "
        + "International License, available at https://creativecommons.org/licenses/by/4.0/legalcode.";

    public async Task<SrdImportResult> ImportAsync(SrdImportSource source, CancellationToken cancellationToken = default)
    {
        var checksum = SrdChecksum.Compute(source.SnapshotDirectory, source.EffectsDirectory);

        // Contenu déjà importé, même dans une version plus ancienne : rien à faire. Deux imports simultanés du
        // même contenu ne créent pas deux versions : le second échoue sur l'index unique du checksum.
        var existing = await db.RulesetVersions
            .Where(v => v.Checksum == checksum)
            .Select(v => (Guid?)v.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is { } existingId)
        {
            return new SrdImportResult(existingId, Created: false);
        }

        var version = new RulesetVersion
        {
            Source = Source,
            Snapshot = Path.GetFileName(Path.TrimEndingDirectorySeparator(source.SnapshotDirectory)),
            Checksum = checksum,
            Attribution = Attribution,
            ImportedAt = timeProvider.GetUtcNow(),
        };

        // Tout est lu et converti avant d'écrire : une donnée invalide arrête l'import sans rien envoyer à la base.
        var snapshot = new SnapshotReader(source.SnapshotDirectory);
        var spells = SpellImport.Read(snapshot, version.Id);
        var items = ItemImport.Read(snapshot, version.Id);
        var conditions = ReferenceImport.ReadConditions(snapshot, version.Id);
        var skills = ReferenceImport.ReadSkills(snapshot, source.EffectsDirectory, version.Id);
        var languages = ReferenceImport.ReadLanguages(source.EffectsDirectory, version.Id);
        var species = SpeciesImport.Read(snapshot, source.EffectsDirectory, version.Id);
        var backgrounds = BackgroundImport.Read(snapshot, source.EffectsDirectory, version.Id);
        var classes = ClassImport.Read(snapshot, source.EffectsDirectory, version.Id);
        var feats = FeatImport.Read(snapshot, source.EffectsDirectory, version.Id);

        // Les compléments ne citent que des slugs qui existent dans cette version.
        var references = new ReferenceCheck(skills, languages, spells, items, classes, feats);
        species.ForEach(s => references.Check(s.Data));
        backgrounds.ForEach(b => references.Check(b.Data));
        classes.ForEach(c => references.Check(c.Data));
        feats.ForEach(f => references.Check(f.Data));

        db.RulesetVersions.Add(version);
        db.Spells.AddRange(spells);
        db.Items.AddRange(items);
        db.Conditions.AddRange(conditions);
        db.Skills.AddRange(skills);
        db.Languages.AddRange(languages);
        db.Species.AddRange(species);
        db.Backgrounds.AddRange(backgrounds);
        db.Classes.AddRange(classes);
        db.Feats.AddRange(feats);

        // Un seul SaveChanges : EF l'exécute dans une transaction, une erreur de la base n'en laisse aucune ligne.
        await db.SaveChangesAsync(cancellationToken);
        return new SrdImportResult(version.Id, Created: true);
    }
}
