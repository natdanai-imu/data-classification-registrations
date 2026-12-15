namespace batch.Interfaces;

public interface IBatchExpireService
{
    Task ProcessExpireAsync(CancellationToken ct);
}