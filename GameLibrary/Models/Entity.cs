using GameLibrary.Exceptions;

namespace GameLibrary.Models;

/// <summary>
/// Base class for everything stored with an identity (players, games).
///
/// Why a Guid and not 1, 2, 3...?
/// <list type="bullet">
/// <item>No collisions: a Guid is 128 random bits, so two IDs will never clash in practice,
/// even when records are created in two copies of the data and merged later.</item>
/// <item>No reuse: with "highest ID + 1", deleting the last player and adding a new one gives
/// the new player the old ID, so old log lines and reports point at the wrong person.
/// A Guid is never reused.</item>
/// <item>Nothing to keep in sync: the ID needs no counter in a file, so it cannot be corrupted.</item>
/// </list>
/// The full ID is long, so the console shows <see cref="ShortId"/> (first 8 characters) and
/// accepts any unique beginning of it, like Git does with commit hashes.
/// </summary>
public abstract class Entity : IEquatable<Entity>
{
    public const int ShortIdLength = 8;

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
            throw new ValidationException("An ID cannot be empty.");
        Id = id;
        IdKey = id.ToString("N"); // 32 lowercase hex digits, no dashes
    }

    public Guid Id { get; }

    /// <summary>The ID as 32 lowercase hex characters. Repositories sort and search on this.</summary>
    public string IdKey { get; }

    public string ShortId => IdKey[..ShortIdLength];

    // Two objects are the same entity when their IDs match, whatever else differs.
    public bool Equals(Entity? other) => other is not null && other.GetType() == GetType() && other.Id == Id;
    public override bool Equals(object? obj) => Equals(obj as Entity);
    public override int GetHashCode() => Id.GetHashCode();

    /// <summary>Turns user input (full Guid, with or without dashes, or a beginning of one) into search form.</summary>
    public static string NormaliseIdText(string text) => text.Trim().Replace("-", string.Empty).ToLowerInvariant();
}
