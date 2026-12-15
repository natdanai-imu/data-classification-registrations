using System.Diagnostics;
using batch.Interfaces;
using batch.Config;
using batch.Models;
using Microsoft.Extensions.Options;
using Quartz;

namespace batch.Jobs;

[DisallowConcurrentExecution]
public class BatchExpireJob : IJob
{
    private readonly IBatchExpireService _service;
    private readonly ILogger<BatchExpireJob> _logger;
    private readonly MessagesOptions _messages;

    public BatchExpireJob(
        IBatchExpireService service,
        ILogger<BatchExpireJob> logger,
        IOptions<BatchSettings> settings)
    {
        _service = service;
        _logger = logger;
        _messages = settings.Value.Messages;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        var sw = Stopwatch.StartNew();

        _logger.LogDebug(
            _messages.JobStarted,
            context.JobDetail.Key,
            context.Trigger.Key,
            context.ScheduledFireTimeUtc,
            context.FireTimeUtc);

        try
        {
            await _service.ProcessExpireAsync(
                context.CancellationToken);

            sw.Stop();

            _logger.LogDebug(
                _messages.JobCompleted,
                context.JobDetail.Key,
                sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();

            _logger.LogError(
                ex,
                _messages.JobFailed,
                context.JobDetail.Key,
                sw.ElapsedMilliseconds);

            throw;
        }
    }
}