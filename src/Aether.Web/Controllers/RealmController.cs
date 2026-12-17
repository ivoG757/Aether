using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Request;
using Aether.Services.Core.Data.Realm.Response;
using Aether.GCommon.Validation;
using Aether.Web.ViewModels.Realm;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace Aether.Web.Controllers
{
    public class RealmController : BaseController
    {
        private readonly IRealmService _realmService;
        public RealmController(IRealmService realmService)
        {
            _realmService = realmService;
        }

        [HttpGet]
        public async Task<IActionResult> In(Guid id, Guid? channelId)
        {
            var request = new GetChannelChatRequest
            {
                ChannelId = channelId,
                RealmId = id
            };

            GetChannelChatResponse response = await _realmService.GetChannelChatAsync(request, GetUserId());

            if (response.Status == ResponseStatus.NotFound)
            {
                return NotFound();
            }
            if (response.Status == ResponseStatus.Forbidden)
            {
                return Forbid();
            }

            if (response.Status == ResponseStatus.GeneralError)
            {
                return StatusCode(500);
            }

            if(response.Status == ResponseStatus.InvalidRequest)
            {
                return StatusCode(400);
            }

            if (response.ChannelId == null)
            {
                var emptyStateModel = new RealmEmptyStateViewModel
                {
                    RealmId = id
                };

                return View("NoChannels", emptyStateModel);
            }

            var model = new RealmChatViewModel
            {
                RealmId = id,
                ChannelId =(Guid)response.ChannelId!,
                ChannelName = (string)response.ChannelName!
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Join(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Length > RealmValidationConstants.InviteInputMaxLength)
            {
                return BadRequest();
            }

            code = code.Trim();

            if (Uri.TryCreate(code, UriKind.Absolute, out Uri? inviteUri))
            {
                var query = QueryHelpers.ParseQuery(inviteUri.Query);
                if (!query.TryGetValue("code", out var inviteCode))
                {
                    return BadRequest();
                }

                code = inviteCode.ToString();
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                return BadRequest();
            }

            var response = await _realmService.GetInvitePreviewAsync(code, GetUserId());

            if (response.Status == ResponseStatus.NotFound)
            {
                return NotFound();
            }

            if (response.Status == ResponseStatus.GeneralError)
            {
                return StatusCode(500);
            }

            if (response.Status == ResponseStatus.InvalidRequest)
            {
                return StatusCode(400);
            }

            var model = new JoinRealmViewModel
            {
                InviteCode = code,
                RealmName = response.RealmName!
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Join(JoinRealmViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var response = await _realmService.JoinByInviteCodeAsync(model.InviteCode, GetUserId());

            if (response.Status == ResponseStatus.NotFound)
            {
                return NotFound();
            }

            if (response.Status == ResponseStatus.Forbidden)
            {
                return Forbid();
            }

            if (response.Status == ResponseStatus.GeneralError)
            {
                return StatusCode(500);
            }

            if (response.Status == ResponseStatus.InvalidRequest)
            {
                return StatusCode(400);
            }

            return RedirectToAction(nameof(In), new { id = response.RealmId });
        }
    }
}
