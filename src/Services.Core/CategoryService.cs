using Aether.Data.Models;
using Aether.Data.Repositories;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Common.Validation;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Response;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Services.Core.Data.Category;
using Services.Core.Data.Category.Request;

namespace Aether.Services.Core
{
    public class CategoryService : ICategoryService
    {
        private readonly ILogger<CategoryService> _logger;
        private readonly IRealmRepository _realmRepository;
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(
            IRealmRepository realmRepository, 
            ILogger<CategoryService> logger, 
            ICategoryRepository categoryRepository)
        {
            _realmRepository = realmRepository;
            _categoryRepository = categoryRepository;
            _logger = logger;
        }

        public async Task<CreateCategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, string userId)
        {
            // TODO: check user permission
            // TODO: fix concurrency issue
            string categoryName = request.CategoryName?.Trim() ?? string.Empty;

            if (!AttributeValidator.IsValid(request, out var errors))
            {
                _logger.LogWarning("Create category request failed for user: {UserId} for realm: {RealmID} with errors: {Errors}",
                    userId, request.RealmId, string.Join(", ", errors.ToList()));

                return new CreateCategoryResponse { Status = ResponseStatus.InvalidRequest };
            }

            try
            {
                Realm? realm = await _realmRepository.All()
                    .Include(r => r.Categories)
                    .SingleOrDefaultAsync(r =>
                        r.Id == request.RealmId &&
                        r.Members.Any(m => m.UserId == userId && !m.IsDeleted));

                if (realm is null)
                {
                    return new CreateCategoryResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                int lastPosition = realm.Categories
                    .Select(category => (int?)category.Position)
                    .Max() ?? -1;

                var category = new Category
                {
                    Name = categoryName,
                    RealmId = realm.Id,
                    Position = lastPosition + 1
                };

                realm.Categories.Add(category);
                await _realmRepository.SaveChangesAsync();

                return new CreateCategoryResponse
                {
                    Status = ResponseStatus.Success,
                    CategoryId = category.Id
                };
            }
            catch (Exception exception)
            {
                _logger.LogError(exception,
                    "Failed to create category in realm {RealmId} for user {UserId}",
                    request.RealmId, userId);

                return new CreateCategoryResponse { Status = ResponseStatus.GeneralError };
            }
        }

        public async Task<ResponseStatus> DeleteCategoryAsync(DeleteCategoryRequest request, string userId)
        {
            // TODO: implement permission check for roles
            //TODO: fix concurrency issue
            int deletedCount = 0;
            try
            {
                deletedCount = await _categoryRepository.All()
                    .Where(c => c.RealmId == request.RealmId)
                    .Where(c => c.Id == request.CategoryId)
                    .Where(c => c.Realm.OwnerId == userId)
                    .ExecuteDeleteAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to delete category {CategoryId} in realm {RealmId} for user {UserId}",
                    request.CategoryId, request.RealmId, userId);

                return ResponseStatus.GeneralError;
            }

            if (deletedCount > 0)
            {
                return ResponseStatus.Success;
            }

            return ResponseStatus.NotFound; //TODO: differentiate between not found and permission denied
        }
    }
}