using Aether.Services.Core.Data.Realm.Request;
using Aether.Services.Core.Data.Realm.Response;

namespace Aether.Services.Core.Contracts
{
    public interface ICategoryService
    {
        Task<CreateCategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, string userId);
    }
}