using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Response;
using Services.Core.Data.Category;
using Services.Core.Data.Category.Request;

namespace Aether.Services.Core.Contracts
{
    public interface ICategoryService
    {
        Task<CreateCategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, string userId);
        Task<ResponseStatus> DeleteCategoryAsync(DeleteCategoryRequest request, string userId);
    }
}