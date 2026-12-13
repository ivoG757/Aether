using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Response;
using Services.Core.Data.Category;
using Services.Core.Data.Category.Request;

namespace Aether.Services.Core.Contracts
{
    public interface ICategoryService
    {
        /// <summary>
        /// Creates a category in the specified realm and assigns it the next available position.
        /// The requester must be an active realm member with the ManageCategories permission,
        /// unless they are the realm owner or have the Administrator permission.
        /// </summary>
        /// <param name="request">Contains the realm ID and category name.</param>
        /// <param name="userId">The identifier of the user creating the category.</param>
        /// <returns>A task whose result contains the operation status and, on success, the new category ID.</returns>
        Task<CreateCategoryResponse> CreateCategoryAsync(
            CreateCategoryRequest request,
            string userId);

        /// <summary>
        /// Deletes a category in the specified realm.
        /// Deleting a category also deletes its channels and messages through database cascade behavior.
        /// The requester must be an active realm member with the ManageCategories permission,
        /// unless they are the realm owner or have the Administrator permission.
        /// </summary>
        /// <param name="request">Contains the realm ID and category ID.</param>
        /// <param name="userId">The identifier of the user deleting the category.</param>
        /// <returns>A task whose result contains the operation status.</returns>
        Task<ResponseStatus> DeleteCategoryAsync(
            DeleteCategoryRequest request,
            string userId);
    }
}
