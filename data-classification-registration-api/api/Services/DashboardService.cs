using api.Interfaces;
using api.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Threading.Tasks;

namespace api.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IMongoCollection<BsonDocument> _registrationCollection;
        private readonly IMongoCollection<BsonDocument> _destructionCollection;

        public DashboardService(IMongoDatabase database)
        {
            _registrationCollection = database.GetCollection<BsonDocument>("registrations");
            _destructionCollection = database.GetCollection<BsonDocument>("destructions");
        }

        public async Task<DashboardResponseDto> GetDashboardDataAsync(string role, string? department, int? year = null, string? filterDepartment = null)
        {
            var response = new DashboardResponseDto();

            var regFilterBuilder = Builders<BsonDocument>.Filter;
            var destFilterBuilder = Builders<BsonDocument>.Filter;

            var baseRegFilter = regFilterBuilder.Empty;
            var baseDestFilter = destFilterBuilder.Empty;

            string effectiveDept = !string.IsNullOrWhiteSpace(filterDepartment) ? filterDepartment.Trim() : (department ?? "").Trim();

            if (!string.IsNullOrWhiteSpace(effectiveDept) && (!role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(filterDepartment)))
            {
                var escapedDept = System.Text.RegularExpressions.Regex.Escape(effectiveDept);
                var deptRegex = new BsonRegularExpression($"^{escapedDept}($|L\\d|_|-|\\s|/)", "i");
                baseRegFilter &= regFilterBuilder.Or(
                    regFilterBuilder.Regex("department", deptRegex),
                    regFilterBuilder.Regex("departMent", deptRegex)
                );
                baseDestFilter &= destFilterBuilder.Or(
                    destFilterBuilder.Regex("department", deptRegex),
                    destFilterBuilder.Regex("departMent", deptRegex)
                );
            }

            if (year.HasValue && year.Value > 0)
            {
                int ceYear = year.Value > 2500 ? year.Value - 543 : year.Value;
                int beYear = ceYear + 543;

                baseRegFilter &= regFilterBuilder.Or(
                    regFilterBuilder.Eq("year", ceYear),
                    regFilterBuilder.Eq("year", beYear)
                );
                baseDestFilter &= destFilterBuilder.Or(
                    destFilterBuilder.Eq("year", ceYear),
                    destFilterBuilder.Eq("year", beYear),
                    destFilterBuilder.Eq("Year", ceYear),
                    destFilterBuilder.Eq("Year", beYear)
                );
            }

            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                // Admin เห็นครบทุกกล่อง
                response.Maker = await GetMakerStatsAsync(baseRegFilter, baseDestFilter);
                response.Checker = await GetApproverStatsAsync(baseRegFilter, baseDestFilter, "Checker");
                response.BuHead = await GetApproverStatsAsync(baseRegFilter, baseDestFilter, "BUHead");
            }
            else if (role.Equals("Maker", StringComparison.OrdinalIgnoreCase))
            {
                response.Maker = await GetMakerStatsAsync(baseRegFilter, baseDestFilter);
            }
            else if (role.Equals("Checker", StringComparison.OrdinalIgnoreCase))
            {
                response.Checker = await GetApproverStatsAsync(baseRegFilter, baseDestFilter, "Checker");
            }
            else if (role.Equals("BUHead", StringComparison.OrdinalIgnoreCase) || role.Equals("BU Head", StringComparison.OrdinalIgnoreCase))
            {
                response.BuHead = await GetApproverStatsAsync(baseRegFilter, baseDestFilter, "BUHead");
            }

            return response;
        }


        // ฟังก์ชันคำนวณตัวเลขฝั่ง Maker

        private async Task<MakerDashboardStats> GetMakerStatsAsync(
            FilterDefinition<BsonDocument> baseRegFilter, 
            FilterDefinition<BsonDocument> baseDestFilter)
        {
            var filterBuilder = Builders<BsonDocument>.Filter;

            // จำนวนข้อมูลทั้งหมด (ลงทะเบียน)
            var totalItems = await _registrationCollection.CountDocumentsAsync(baseRegFilter);

            // เอกสารที่ถูกตีกลับ (MA=Checkerคืน, MA=BUHeadคืน, DS=Checkerคืนทำลาย, DS=BUHeadคืนทำลาย)
            var returnedRegFilter = baseRegFilter & filterBuilder.In("validateStatus", new[] { "MA02", "MA03" });
            var returnedDestFilter = baseDestFilter & filterBuilder.In("validateStatus", new[] { "DS03", "DS04" });
            var returnedCount = await _registrationCollection.CountDocumentsAsync(returnedRegFilter) +
                                await _destructionCollection.CountDocumentsAsync(returnedDestFilter);

            // เอกสารที่อนุมัติแล้ว (BU=ลงทะเบียนสำเร็จ, DESTROYED=ทำลายสำเร็จ)
            var approvedRegFilter = baseRegFilter & filterBuilder.Eq("validateStatus", "BU02");
            var approvedDestFilter = baseDestFilter & filterBuilder.Eq("validateStatus", "DESTROYED");
            var approvedCount = await _registrationCollection.CountDocumentsAsync(approvedRegFilter) +
                                await _destructionCollection.CountDocumentsAsync(approvedDestFilter);

            // รอบทำลายเดือนนี้ (ดึงจากสถานะ DS, Expired, Overdue)
            var dueDestFilter = baseDestFilter & (filterBuilder.In("status", new[] { "Expired", "Overdue" }) | filterBuilder.Eq("validateStatus", "DS05"));
            var destructionDueCount = await _destructionCollection.CountDocumentsAsync(dueDestFilter);

            return new MakerDashboardStats
            {
                TotalItems = totalItems,
                ReturnedItems = returnedCount,
                ApprovedItems = approvedCount,
                DestructionDueThisMonth = destructionDueCount,
                Classification = new ProgressStats { CompletedPercent = 50, InProgressPercent = 45, NotStartedPercent = 5 }, // ค่าสมมติ
                Destruction = new ProgressStats { CompletedPercent = 50, InProgressPercent = 25, NotStartedPercent = 25 } // ค่าสมมติ
            };
        }

        private async Task<ApproverDashboardStats> GetApproverStatsAsync(
            FilterDefinition<BsonDocument> baseRegFilter, 
            FilterDefinition<BsonDocument> baseDestFilter, 
            string roleType)
        {
            var filterBuilder = Builders<BsonDocument>.Filter;
            string[] pendingRegStatuses = roleType == "Checker" ? new[] { "CK01" } : new[] { "BU01" };
            string[] pendingDestStatuses = roleType == "Checker" ? new[] { "DS01" } : new[] { "DS02" };
            
            string[] returnedRegStatuses = roleType == "Checker" ? new[] { "MA02" } : new[] { "MA03" };
            string[] returnedDestStatuses = roleType == "Checker" ? new[] { "DS03" } : new[] { "DS04" };

            string[] rejectedRegStatuses = roleType == "Checker" ? new[] { "CK02" } : new[] { "BU03" };

            var pendingReg = await _registrationCollection.CountDocumentsAsync(baseRegFilter & filterBuilder.In("validateStatus", pendingRegStatuses));
            var pendingDest = await _destructionCollection.CountDocumentsAsync(baseDestFilter & filterBuilder.In("validateStatus", pendingDestStatuses));

            var returnedReg = await _registrationCollection.CountDocumentsAsync(baseRegFilter & filterBuilder.In("validateStatus", returnedRegStatuses));
            var returnedDest = await _destructionCollection.CountDocumentsAsync(baseDestFilter & filterBuilder.In("validateStatus", returnedDestStatuses));

            var rejectedReg = await _registrationCollection.CountDocumentsAsync(baseRegFilter & filterBuilder.In("validateStatus", rejectedRegStatuses));

            return new ApproverDashboardStats
            {
                PendingApproval = pendingReg + pendingDest,
                ReturnedItems = returnedReg + returnedDest,
                RejectedItems = rejectedReg,
                ApprovedItems = 15,
                
                Classification = new ProgressStats { CompletedPercent = 50, InProgressPercent = 40, NotStartedPercent = 10 },
                Destruction = new ProgressStats { CompletedPercent = 60, InProgressPercent = 20, NotStartedPercent = 20 }
            };
        }
    }
}