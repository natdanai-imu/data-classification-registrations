using api.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IRegistrationRepository
    {
        Task BulkWriteRegistrationsAsync(List<MongoDB.Driver.InsertOneModel<DataRegistration>> models);
        IQueryable<DataRegistration> GetQueryable();
        Task InsertManyAsync(IEnumerable<DataRegistration> entities);
        Task InsertAsync(DataRegistration entity);
        void Update(DataRegistration entity);
        DataRegistration? GetById(string id);
        void Delete(string id);
        List<DataRegistration> GetFilter(System.Linq.Expressions.Expression<System.Func<DataRegistration, bool>> filter, int limit = 1000);
        int GetNextSequence(string departmentCode, int year);
        IEnumerable<DataClassInfo> SearchRegistrations(QueryParameters queryParams);
        Task UpdateSequenceSync(Dictionary<(string Dept, int Year), int> sequenceCache);
        Task<List<string>> GetClassificationLevelsAsync();
        IEnumerable<DataClassInfo> GetDestructionListByMaker(string makerCode);
    }
}