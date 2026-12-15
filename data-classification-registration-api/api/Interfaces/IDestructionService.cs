using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Models;
using Microsoft.AspNetCore.Http;
using api.Models.datadestruction;

namespace api.Interfaces
{
    public interface IDestructionService
    {
        Task<CreateDestructionDto> SaveDestructionFormAsync(CreateDestructionDto input);
        Task<bool> UploadDestructionEvidenceAsync(string id, List<api.Controllers.EvidenceBase64Input> files, string? updatedBy = null, string? destructionMethod = null);
        Task<List<DestructionEvidence>> GetEvidenceListByDestructionIdAsync(string destructionId);
        Task<bool> CheckerApproveDestruction(string id, string approverName);
        Task<bool> BuHeadApproveDestruction(string id, string actorName);
        Task<bool> ReturnDestruction(string id, string actorName, string role, string? remark);
        Task<bool> RejectDestruction(string id, string actorName, string role, string? remark);
        object GetDestructionSchedule(QueryParameters queryParams);
        List<DataRegistration> GetPendingBuHeadApprovals();
        object GetViewInboxDestruction(string? checkCode, string? buHeadCode, string? role);
        List<DashboardObject> GetDestructionDashboard(string? filter);
        Task<DataDestruction?> GetDestructionScheduleByIdAsync(string id);
        Task<List<object>> GetDestructionHistoryAsync(string documentId);

    }
}