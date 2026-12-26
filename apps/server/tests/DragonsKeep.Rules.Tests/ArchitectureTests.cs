namespace DragonsKeep.Rules.Tests;

/// <summary>
/// Le moteur est une bibliothèque C# pure (ADR-0001) : il ne lit jamais la base et ne connaît pas HTTP.
/// Vérifié sur les références de l'assembly compilé, sans paquet d'analyse d'architecture.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly string[] _forbiddenPrefixes = ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql"];

    [Fact]
    public void Rules_ReferencesNeitherAspNetCoreNorEfCoreNorNpgsql()
    {
        var references = typeof(RulesJson).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        // Garde-fou du test lui-même : la liste n'est pas vide (System.Text.Json au moins).
        Assert.Contains("System.Text.Json", references);
        Assert.DoesNotContain(references, name => _forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }

    [Fact]
    public void Rules_ReferencesNoOtherProjectOfTheSolution()
    {
        // Le moteur ne lance pas de dés : l'API tire et stocke, le moteur ne fait que calculer.
        var references = typeof(RulesJson).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        Assert.DoesNotContain(references, name => name.StartsWith("DragonsKeep.", StringComparison.Ordinal));
    }
}
