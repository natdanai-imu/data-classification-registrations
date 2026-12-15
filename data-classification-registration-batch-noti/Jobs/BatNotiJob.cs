using batch.Models;
using batch.Services;
using Quartz;

namespace batch.Jobs;

[DisallowConcurrentExecution]
public class BatNotiJob : IJob
{
    private readonly BatNotiService _service;
    private readonly BatchRunState _state;

    public BatNotiJob(BatNotiService service, BatchRunState state)
    {
        _service = service;
        _state = state;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _state.IsRunning = true;
        _state.RunStartedUtc = DateTimeOffset.UtcNow;

        try
        {
            await _service.RunAsync(context.CancellationToken);
        }
        finally
        {
            _state.IsRunning = false;
        }
    }
}
