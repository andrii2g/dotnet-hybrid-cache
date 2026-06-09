namespace CentralizedHybridCache;

public readonly record struct CacheTag
{
    public const string Wildcard = "*";

    public CacheTag(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Cache tag cannot be empty.", nameof(value));
        }

        if (value == Wildcard)
        {
            throw new ArgumentException(
                "The wildcard tag is reserved for RemoveAllAsync and cannot be attached to cache entries.",
                nameof(value));
        }

        Value = value.Trim().ToLowerInvariant();
    }

    public string Value { get; }

    public override string ToString() => Value;

    public static string Normalize(string tag)
    {
        return new CacheTag(tag).Value;
    }
}
