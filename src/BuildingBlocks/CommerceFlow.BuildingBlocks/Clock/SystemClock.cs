namespace CommerceFlow.BuildingBlocks;

/// <summary>The system UTC clock.</summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
