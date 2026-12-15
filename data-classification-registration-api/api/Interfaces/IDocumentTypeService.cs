using api.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace api.Interfaces
{
    public interface IDocumentTypeService
    {
        List<DocumentType> GetAll(string? keyword = null, string? status = null, int? pageNumber = null, int? pageSize = null);
        DocumentType? GetById(string id);
        Task<DocumentType> Create(DocumentType documentType);
        Task<bool> Update(string id, DocumentType documentType);
        Task<bool> Delete(string id);
    }
}