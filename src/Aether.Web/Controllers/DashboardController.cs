using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data.Realm.Request;
using Aether.Services.Core.Data.Realm.Response;
using Aether.Services.Core.Data.User.Request;
using Aether.Services.Core.Data.User.Response;
using Aether.GCommon.Pagination;
using Aether.Web.ViewModels.Dashboard;
using Microsoft.AspNetCore.Mvc;
using Aether.Services.Core.Data;
using Microsoft.Extensions.Configuration;

namespace Aether.Web.Controllers
{
    public class DashboardController : BaseController
    {
        private readonly IUserService _userService;
        private readonly IRealmService _realmService;
        private readonly IConfiguration _configuration;
        public DashboardController(
            IUserService userService, IRealmService realmService, IConfiguration configuration)
        {
            _userService = userService;
            _realmService = realmService;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, string? searchTerm = null)
        {
            int pageSize = Math.Clamp(
                _configuration.GetValue<int?>("Dashboard:RealmPageSize") ?? PaginationConstants.DefaultRealmPageSize,
                1,
                PaginationConstants.MaximumRealmPageSize);

            page = Math.Max(page, 1);
            searchTerm = searchTerm?.Trim();
            string userId = GetUserId();

            int totalCount = await _userService.GetJoinedRealmsCountAsync(userId, searchTerm);
            int totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            if (totalPages == 0)
            {
                page = 1;
            }
            else if (page > totalPages)
            {
                return RedirectToAction(nameof(Index), new { page = totalPages, searchTerm });
            }

            GetJoinedRealmsRequest request = new()
            {
                SearchTerm = searchTerm,
                Skip = (page - 1) * pageSize,
                Take = pageSize
            };

            IReadOnlyCollection<JoinedRealmsResponse> realms =
                await _userService.GetJoinedRealmsInfoAsync(request, userId);

            DashboardViewModel viewModel = new()
            {
                Realms = realms.Select(realm => new RealmInfoViewModel
                {
                    RealmId = realm.Id,
                    RealmName = realm.Name,
                    RealmDescription = realm.Description,
                    Icon = realm.Icon,
                    MemberCount = realm.MemberCount
                }).ToArray(),
                PageNumber = page,
                TotalPages = totalPages,
                SearchTerm = searchTerm
            };

            return View(viewModel);
        }

        [HttpGet]
        public IActionResult CreateRealm()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateRealm(CreateRealmViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(viewModel);
            }

            var request = new CreateRealmRequest
            {
                RealmName = viewModel.RealmName,
                Description = viewModel.RealmDescription,
                Icon = viewModel.Icon,
                IsPublic = viewModel.IsPublic
            };

            CreateRealmResponse response = await _realmService.CreateAsync(request, GetUserId());

            if(response.Status == ResponseStatus.GeneralError)
            {
                return StatusCode(500);
            }
            if(response.Status == ResponseStatus.InvalidRequest)
            {
                return BadRequest();
            }

            return RedirectToAction(nameof(RealmController.In), "Realm", new { id = response.RealmId } );
        }
    }
}
