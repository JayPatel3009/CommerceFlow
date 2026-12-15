namespace CommerceFlow.BuildingBlocks;

/// <summary>
/// Stores the correlation id in <see cref="AsyncLocal{T}"/> so it flows with the asynchronous call.
/// Register one instance for the process. Each instance keeps its own flow.
/// </summary>
public sealed class AsyncLocalCorrelationIdAccessor : ICorrelationIdAccessor
{
    private readonly AsyncLocal<string?> _current = new();

    /// <inheritdoc />
    public string? CorrelationId => _current.Value;

    /// <inheritdoc />
    public IDisposable BeginScope(string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        var previous = _current.Value;
        _current.Value = correlationId;
        return new Scope(this, previous);
    }

    private sealed class Scope : IDisposable
    {
        private readonly AsyncLocalCorrelationIdAccessor _owner;
        private readonly string? _previous;
        private bool _disposed;

        public Scope(AsyncLocalCorrelationIdAccessor owner, string? previous)
        {
            _owner = owner;
            _previous = previous;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _owner._current.Value = _previous;
        }
    }
}
