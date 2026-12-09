namespace DragonsKeep.Infrastructure;

/// <summary>
/// Entité horodatée : <see cref="TimestampsInterceptor"/> remplit ces champs
/// à chaque SaveChanges. Le code applicatif ne les écrit jamais lui-même.
/// </summary>
public interface IHasTimestamps
{
    DateTimeOffset CreatedAt { get; set; }

    DateTimeOffset UpdatedAt { get; set; }
}
