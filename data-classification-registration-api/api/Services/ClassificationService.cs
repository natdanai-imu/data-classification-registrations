using System;
using System.Collections.Generic;
using System.Linq;
using api.Interfaces;
using api.Models;
using MongoDB.Driver;

namespace api.Services
{
    public class ClassificationService : IClassificationService
    {
        private readonly IRegistrationRepository _repo;

        public ClassificationService(IRegistrationRepository repo)
        {
            _repo = repo;
        }

        public object GetPendingFiles(string? department = null, int? pageNumber = null, int? pageSize = null)
        {
            var query = _repo.GetQueryable()
                .Where(x => x.validateStatus != null && (x.validateStatus.Contains("Pending") || x.validateStatus == "CK01" || x.validateStatus == "BU01"));

            if (!string.IsNullOrWhiteSpace(department))
            {
                query = query.Where(x => x.departMent != null && x.departMent.Contains(department.Trim()));
            }

            int limit = pageSize.HasValue && pageSize.Value > 0 ? pageSize.Value : 50;
            int skip = pageNumber.HasValue && pageNumber.Value > 1 ? (pageNumber.Value - 1) * limit : 0;

            return query.Skip(skip).Take(limit).ToList();
        }

        public bool UpdateClassification(string id, string level)
        {
            var entity = _repo.GetById(id);
            if (entity == null) return false;

            entity.classificationLevel = level;
            entity.updatedAt = DateTime.UtcNow;

            _repo.Update(entity);
            return true;
        }

        public bool ApproveClassification(string id, string approverName, string approverRole)
        {
            var entity = _repo.GetById(id);
            if (entity == null) return false;

            // เช็คสถานะตาม role ของผู้ approve
            if (approverRole.ToLower() == "checker" && entity.validateStatus != "CK01") return false;
            if (approverRole.ToLower() == "buhead" && entity.validateStatus != "BU01") return false;

            // เปลี่ยนสถานะตาม workflow
            if (approverRole.ToLower() == "checker")
            {
                entity.validateStatus = "BU01"; // CK01 → BU01 (ส่งต่อให้ BU Head)
            }
            else if (approverRole.ToLower() == "buhead")
            {
                entity.validateStatus = "BU02"; // BU01 → BU02 (อนุมัติสำเร็จ)
            }

            entity.updatedAt = DateTime.UtcNow;
            entity.classificationReason = $"Approved by {approverRole}: {approverName} at {DateTime.UtcNow:dd/MM/yyyy}";

            _repo.Update(entity);
            return true;
        }

        public bool RejectClassification(string id, string approverName, string approverRole, string rejectReason)
        {
            var entity = _repo.GetById(id);
            if (entity == null) return false;

            // เช็คสถานะตาม role ของผู้ reject
            if (approverRole.ToLower() == "checker" && entity.validateStatus != "CK01") return false;
            if (approverRole.ToLower() == "buhead" && entity.validateStatus != "BU01") return false;

            // เปลี่ยนสถานะตาม workflow
            if (approverRole.ToLower() == "checker")
            {
                entity.validateStatus = "CK02"; // CK01 → CK02 (ไม่อนุมัติโดย Checker)
            }
            else if (approverRole.ToLower() == "buhead")
            {
                entity.validateStatus = "BU03"; // BU01 → BU03 (ไม่อนุมัติโดย BU Head)
            }

            entity.updatedAt = DateTime.UtcNow;
            entity.classificationReason = $"Rejected by {approverRole}: {approverName}. Reason: {rejectReason}";

            _repo.Update(entity);
            return true;
        }

        public bool ReturnToMaker(string id, string approverName, string returnReason)
        {
            var entity = _repo.GetById(id);
            if (entity == null) return false;

            // ReturnToMaker ต้องรู้ว่าใครเป็นคน return (Checker หรือ BU Head)
            // ตรวจสอบจากสถานะปัจจุบัน
            if (entity.validateStatus == "CK01")
            {
                entity.validateStatus = "MA02"; // CK01 → MA02 (Checker return)
            }
            else if (entity.validateStatus == "BU01")
            {
                entity.validateStatus = "MA03"; // BU01 → MA03 (BU Head return)
            }
            else
            {
                return false; // สถานะไม่ถูกต้อง
            }

            entity.updatedAt = DateTime.UtcNow;
            entity.classificationReason = $"Returned by {approverName}. Reason: {returnReason}";

            _repo.Update(entity);
            return true;
        }
    }
}