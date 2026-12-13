using Aether.Data.Models;
using Aether.Data.Models.Enums;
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
        private readonly IPermissionService _permissionService;

        public CategoryService(
            IRealmRepository realmRepository,
            ICategoryRepository categoryRepository,
            IPermissionService permissionService,
            ILogger<CategoryService> logger)
        {
            _realmRepository = realmRepository;
            _categoryRepository = categoryRepository;
            _permissionService = permissionService;
            _logger = logger;
        }

        public async Task<CreateCategoryResponse> CreateCategoryAsync(
            CreateCategoryRequest request,
            string userId)
        {
            if (request.RealmId == Guid.Empty ||
                string.IsNullOrWhiteSpace(userId))
            {
                return new CreateCategoryResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            // TODO: handle concurrent category creation
            string categoryName = request.CategoryName?.Trim() ?? string.Empty;
            request.CategoryName = categoryName;

            if (!AttributeValidator.IsValid(request, out var errors))
            {
                _logger.LogWarning(
                    "Create category request failed for user {UserId} in realm {RealmId}: {Errors}",
                    userId,
                    request.RealmId,
                    string.Join(", ", errors.Select(error => error.ErrorMessage)));

                return new CreateCategoryResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                ResponseStatus permissionStatus = await _permissionService.CheckRealmPermissionAsync(
                    userId,
                    request.RealmId,
                    RealmPermission.ManageCategories);

                if (permissionStatus != ResponseStatus.Success)
                {
                    return new CreateCategoryResponse
                    {
                        Status = permissionStatus
                    };
                }

                var realmInfo = await _realmRepository
                    .AllAsNoTracking()
                    .Where(realm => realm.Id == request.RealmId)
                    .Select(realm => new
                    {
                        RealmId = realm.Id,
                        NextPosition = (realm.Categories.Select(category => (int?)category.Position).Max() ?? -1) + 1
                    })
                    .SingleOrDefaultAsync();

                if (realmInfo is null)
                {
                    return new CreateCategoryResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                var category = new Category
                {
                    Name = categoryName,
                    RealmId = realmInfo.RealmId,
                    Position = realmInfo.NextPosition
                };

                await _categoryRepository.AddAsync(category);
                await _categoryRepository.SaveChangesAsync();

                return new CreateCategoryResponse
                {
                    Status = ResponseStatus.Success,
                    CategoryId = category.Id
                };
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to create category in realm {RealmId} for user {UserId}", request.RealmId, userId);

                return new CreateCategoryResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }

        public async Task<ResponseStatus> DeleteCategoryAsync(
            DeleteCategoryRequest request,
            string userId)
        {
            if (request.RealmId == Guid.Empty ||
                request.CategoryId == Guid.Empty ||
                string.IsNullOrWhiteSpace(userId))
            {
                return ResponseStatus.InvalidRequest;
            }

            try
            {
                ResponseStatus permissionStatus = await _permissionService.CheckRealmPermissionAsync(
                    userId,
                    request.RealmId,
                    RealmPermission.ManageCategories);

                if (permissionStatus != ResponseStatus.Success)
                {
                    return permissionStatus;
                }

                Category? category = await _categoryRepository
                    .All()
                    .SingleOrDefaultAsync(category =>
                    category.Id == request.CategoryId &&
                    category.RealmId == request.RealmId);

                if (category is null)
                {
                    return ResponseStatus.NotFound;
                }

                _categoryRepository.Remove(category);
                int deletedCount = await _categoryRepository.SaveChangesAsync();

                return deletedCount > 0 ? ResponseStatus.Success : ResponseStatus.NotFound;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to delete category {CategoryId} in realm {RealmId} for user {UserId}",
                    request.CategoryId,
                    request.RealmId,
                    userId);

                return ResponseStatus.GeneralError;
            }
        }
    }
}
