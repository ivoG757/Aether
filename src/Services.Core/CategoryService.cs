using Aether.Data.Models;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Common.Validation;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Request;
using Aether.Services.Core.Data.Realm.Response;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aether.Services.Core
{
    public class CategoryService : ICategoryService
    {
        private readonly ILogger<CategoryService> _logger;
        private readonly IRealmRepository _realmRepository;

        public CategoryService(IRealmRepository realmRepository, ILogger<CategoryService> logger)
        {
            _realmRepository = realmRepository;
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
    }
}