using System.Collections.Generic;
using System.Threading.Tasks;
using api.Models.datadestruction;

namespace api.Interfaces
{
    public interface IDestructionRepository
    {
        Task<DestructionEvidence?> GetEvidenceByDestructionIdAsync(string destructionId);
        Task InsertEvidenceAsync(DestructionEvidence evidence);
        Task InsertManyEvidenceAsync(List<DestructionEvidence> evidences);
        Task<bool> UpdateEvidenceAsync(DestructionEvidence evidence);
        Task<List<DestructionEvidence>> GetEvidenceListByDestructionIdAsync(string destructionId);
        Task DeleteEvidenceByDestructionIdAsync(string destructionId);
        Task InsertDestructionAsync(DataDestruction destruction);
        Task<DataDestruction?> GetDestructionByIdAsync(string id);
        Task<bool> UpdateDestructionAsync(DataDestruction destruction);
        IQueryable<DataDestruction> GetQueryable();
        List<DataDestruction> GetPendingDestructionsByStatus(string status);
        List<DataDestruction> GetInboxDestructions(string? checkCode, string? buHeadCode, string? role);
        Task<DataDestruction?> GetDestructionByRegistrationIdAsync(string registrationId);
        Task<List<DataDestruction>> GetDestructionsByFilterAsync(string? department, string? makerCode, string? documentName, List<string>? statuses);
        Task<long> CountDestructionsByStatusAsync(string status, string? searchFilter);
    }
}