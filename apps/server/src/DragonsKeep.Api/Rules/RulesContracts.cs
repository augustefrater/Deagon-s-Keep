namespace DragonsKeep.Api.Rules;

/// <summary>La version courante des règles. Le front affiche <c>Attribution</c>, exigée par CC BY 4.0.</summary>
public sealed record RulesetVersionResponse(Guid Id, string Source, string Attribution, DateTimeOffset ImportedAt);
