using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Channel;
using Aether.Services.Core.Data.Channel.Request;
using Aether.Services.Core.Data.Channel.Response;
using Aether.Web.ViewModels.Category;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Aether.Web.Controllers.ApiControllers
{
    [ApiController]
    [Authorize]
    [Route("api/realms/{realmId:guid}/categories/{categoryId:guid}/channels")]
    public class ChannelController : ControllerBase
    {
        private readonly IChannelService _channelService;

        public ChannelController(IChannelService channelService)
        {
            _channelService = channelService;
        }
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateAsync(
            Guid realmId, Guid categoryId, [FromBody] CreateChannelInputModel input)
        {
            if (!Enum.TryParse<ChannelType>(
                input.ChannelType, ignoreCase: true,
                out var channelType) || !Enum.IsDefined(channelType))
            {
                return BadRequest(new { error = "ChannelType must be Text or Voice." });
            }

            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var request = new CreateChannelRequest
            {
                RealmId = realmId,
                CategoryId = categoryId,
                ChannelType = channelType,
                ChannelName = input.ChannelName?.Trim() ?? string.Empty
            };

            CreateChannelResponse response = await _channelService.CreateChannelAsync(request, userId);
            switch (response.Status)
            {
                case ResponseStatus.Success:
                    if (channelType == ChannelType.Voice)
                    {
                        return RedirectToAction(nameof(RealmController.In), "Realm", new { id = realmId });
                    }

                    return RedirectToAction(nameof(RealmController.In), "Realm",
                        new { id = realmId, channelId = response.ChannelId });


                case ResponseStatus.InvalidRequest: return BadRequest();

                case ResponseStatus.NotFound: return NotFound();

                case ResponseStatus.Forbidden:
                    return StatusCode(StatusCodes.Status403Forbidden);


                default: return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
