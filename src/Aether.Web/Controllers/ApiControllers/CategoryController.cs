using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Request;
using Aether.Web.ViewModels.Category;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Aether.Web.Controllers.ApiControllers
{
    [ApiController]
    [Authorize]
    [Route("api/realms/{realmId:guid}/categories")]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            Guid realmId, [FromBody] CreateCategoryInputModel input)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var response = await _categoryService.CreateCategoryAsync(new CreateCategoryRequest
            {
                RealmId = realmId,
                CategoryName = input.CategoryName?.Trim() ?? string.Empty
            }, userId);

            return response.Status switch
            {
                ResponseStatus.Success => StatusCode(
                    StatusCodes.Status201Created,
                    new { response.CategoryId }),
                ResponseStatus.InvalidRequest => BadRequest(),
                ResponseStatus.NotFound => NotFound(),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }
    }
}
