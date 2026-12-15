using api.Interfaces;
using api.Models.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace api.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly IMongoCollection<DepartmentDropdown> _departmentCollection;

        public DepartmentRepository(IConfiguration configuration)
        {
            var connectionString = configuration.GetSection("MongoDbSettings:MongoDbConnection").Value;
            var databaseName = configuration.GetSection("MongoDbSettings:DatabaseName").Value;

            var client = new MongoClient(connectionString);
            var database = client.GetDatabase(databaseName);

            _departmentCollection = database.GetCollection<DepartmentDropdown>("department_level");
        }

        public async Task<List<DepartmentDropdown>> GetAllActiveDepartmentsAsync(string? level, string? department)
        {
            return await _departmentCollection
                    .Find(BuildDepartmentCriteriaFilter(level, department))
                    .ToListAsync();
        }

        public async Task<List<DepartmentDropdown>> GetActiveDepartmentsByCriteriaAsync(string? level, string? department)
        {
            return await _departmentCollection
                .Find(BuildDepartmentCriteriaFilter(level, department))
                .ToListAsync();
        }

        // criteria ว่างได้: ถ้าไม่ส่ง level/department จะคืน active ทั้งหมด (ใช้โหลดต้นไม้เต็ม)
        private static FilterDefinition<DepartmentDropdown> BuildDepartmentCriteriaFilter(string? level, string? department)
        {
            var filter = Builders<DepartmentDropdown>.Filter.Eq(x => x.IsActive, true);
            if (!string.IsNullOrWhiteSpace(level))
                filter &= Builders<DepartmentDropdown>.Filter.Eq(x => x.Level, level);
            if (!string.IsNullOrWhiteSpace(department))
                filter &= Builders<DepartmentDropdown>.Filter.Eq(x => x.DepartmentCode, department);
            return filter;
        }
    }
}