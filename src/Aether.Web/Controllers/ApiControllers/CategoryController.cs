using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Web.ViewModels.Category;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Core.Data.Category;
using Services.Core.Data.Category.Request;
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
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Guid>> Create(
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
                ResponseStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }

        [HttpDelete]
        [Route("{categoryId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> Delete(
            Guid realmId, Guid categoryId)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }
            var status = await _categoryService.DeleteCategoryAsync(new DeleteCategoryRequest
            {
                RealmId = realmId,
                CategoryId = categoryId
            }, userId);

            return status switch
            {
                ResponseStatus.Success => NoContent(),
                ResponseStatus.InvalidRequest => BadRequest(),
                ResponseStatus.NotFound => NotFound(),
                ResponseStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }
    }
}
