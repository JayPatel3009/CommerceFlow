namespace CommerceFlow.BuildingBlocks;

/// <summary>
/// The correlation id of the operation in progress, when one has been established.
/// </summary>
public interface ICorrelationIdAccessor
{
    /// <summary>The active correlation id, or <see langword="null"/> when no scope is open.</summary>
    string? CorrelationId { get; }

    /// <summary>
    /// Makes <paramref name="correlationId"/> the current id until the returned scope is disposed.
    /// Nested scopes restore the previous id.
    /// </summary>
    /// <param name="correlationId">The id to establish. Blank values are rejected.</param>
    IDisposable BeginScope(string correlationId);
}
