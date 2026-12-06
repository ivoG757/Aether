using Aether.Services.Core.Contracts;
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
        public async Task<IActionResult> CreateAsync(
            Guid realmId, Guid categoryId, [FromBody] CreateChannelInputModel input)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }


            return await _channelService.CreateChannelAsync(new Services.Core.Data.Channel.Request.CreateChannelRequest
            {
                RealmId = realmId,
                CategoryId = categoryId,
                ChannelName = input.ChannelName?.Trim() ?? string.Empty
            }, userId) 
                switch
            {
                var response when response.Status == Services.Core.Data.ResponseStatus.Success =>
                    StatusCode(StatusCodes.Status201Created, new { response.ChannelId }),
                var response when response.Status == Services.Core.Data.ResponseStatus.InvalidRequest =>
                    BadRequest(),
                var response when response.Status == Services.Core.Data.ResponseStatus.NotFound =>
                    NotFound(),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            }; // TODO: fix later, this is AI generated bullshit, but I don't want to make a new response type just for this. I should probably just return the channel id in the response,
               // but that would require changing the service layer, which is a pain.
        }
    }
}
