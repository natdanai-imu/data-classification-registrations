namespace batch.Models;

public sealed class BatchRunState
{
    private volatile bool _isRunning;

    public bool IsRunning
    {
        get => _isRunning;
        set => _isRunning = value;
    }

    public DateTimeOffset RunStartedUtc { get; set; }
}
