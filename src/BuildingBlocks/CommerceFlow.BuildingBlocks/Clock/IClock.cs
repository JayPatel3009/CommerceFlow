namespace CommerceFlow.BuildingBlocks;

/// <summary>
/// The current time. Callers take this dependency so a test can supply a fixed instant.
/// </summary>
public interface IClock
{
    /// <summary>The current UTC instant.</summary>
    DateTimeOffset UtcNow { get; }
}
