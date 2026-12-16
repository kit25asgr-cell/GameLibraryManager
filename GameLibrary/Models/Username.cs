using System.Text.RegularExpressions;
using GameLibrary.Exceptions;

namespace GameLibrary.Models;

/// <summary>
/// Value object for a username. Instead of passing plain strings around and hoping every
/// method remembers to trim, check the length and compare ignoring case, the rules live
/// here once. A <see cref="Username"/> object can only exist if it is valid, and two
/// usernames that differ only in case are equal, so a uniqueness check cannot get it wrong.
/// </summary>
public sealed class Username : IEquatable<Username>
{
    public const int MinLength = 3;
    public const int MaxLength = 20;
    private static readonly Regex AllowedCharacters = new("^[A-Za-z0-9_]+$", RegexOptions.Compiled);

    private Username(string value) => Value = value;

    public string Value { get; }

    public static Username Create(string? text)
    {
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
            throw new ValidationException($"Username must be {MinLength}-{MaxLength} characters long.");
        if (!AllowedCharacters.IsMatch(trimmed))
            throw new ValidationException("Username may only contain letters, digits and underscores.");
        return new Username(trimmed);
    }

    public bool Contains(string text) => Value.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);

    public bool Equals(Username? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => Equals(obj as Username);
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Value);
    public override string ToString() => Value;

    public static bool operator ==(Username? left, Username? right) => left?.Equals(right) ?? right is null;
    public static bool operator !=(Username? left, Username? right) => !(left == right);
}
