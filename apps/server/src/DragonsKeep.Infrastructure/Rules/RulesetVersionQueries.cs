using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Infrastructure.Rules;

public static class RulesetVersionQueries
{
    /// <summary>
    /// La version courante : la dernière importée. L'id départage deux imports de même date (UUID v7, croissant).
    /// null tant que le SRD n'a jamais été importé.
    /// </summary>
    public static Task<Guid?> CurrentIdAsync(this IQueryable<RulesetVersion> versions, CancellationToken cancellationToken = default) =>
        versions
            .OrderByDescending(v => v.ImportedAt)
            .ThenByDescending(v => v.Id)
            .Select(v => (Guid?)v.Id)
            .FirstOrDefaultAsync(cancellationToken);
}
