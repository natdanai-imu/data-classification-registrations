using MongoDB.Bson;
using batch.Models.Entities;

namespace batch.Interfaces;

public interface IDataRegistrationRepository
{
    Task<long> GetValidApprovedCountAsync(
        CancellationToken ct);
    IAsyncEnumerable<DataRegistration> StreamValidApprovedRegistrationsAsync(
        CancellationToken ct);
}