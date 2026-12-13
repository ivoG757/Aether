using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Common.Validation;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Channel;
using Aether.Services.Core.Data.Channel.Request;
using Aether.Services.Core.Data.Channel.Response;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aether.Services.Core
{
    public class ChannelService : IChannelService
    {
        private readonly ILogger<ChannelService> _logger;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IPermissionService _permissionService;

        public ChannelService(
            ICategoryRepository categoryRepository,
            IPermissionService permissionService,
            ILogger<ChannelService> logger)
        {
            _categoryRepository = categoryRepository;
            _permissionService = permissionService;
            _logger = logger;
        }

        public async Task<CreateChannelResponse> CreateChannelAsync(
            CreateChannelRequest request,
            string userId)
        {
            request.ChannelName = request.ChannelName?.Trim() ?? string.Empty;

            if (!AttributeValidator.IsValid(request, out var errors) ||
                request.RealmId == Guid.Empty ||
                request.CategoryId == Guid.Empty ||
                !Enum.IsDefined(request.ChannelType) ||
                string.IsNullOrWhiteSpace(userId))
            {
                _logger.LogWarning(
                    "Invalid channel creation request for realm {RealmId}, category {CategoryId}, user {UserId}: {Errors}",
                    request.RealmId,
                    request.CategoryId,
                    userId,
                    string.Join("; ", errors.Select(error => error.ErrorMessage)));

                return new CreateChannelResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                ResponseStatus permissionStatus = await _permissionService.CheckRealmPermissionAsync(
                    userId,
                    request.RealmId,
                    RealmPermission.ManageChannels);

                if (permissionStatus != ResponseStatus.Success)
                {
                    return new CreateChannelResponse
                    {
                        Status = permissionStatus
                    };
                }

                var categoryInfo = await _categoryRepository.All()
                    .Where(category => 
                    category.Id == request.CategoryId && 
                    category.RealmId == request.RealmId)
                    .Select(category => new
                    {
                        Category = category,
                        NextPosition = (category.Channels.Select(channel => (int?)channel.Position).Max() ?? -1) + 1
                    })
                    .SingleOrDefaultAsync();

                if (categoryInfo is null)
                {
                    return new CreateChannelResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                BaseChannel channel = request.ChannelType switch
                {
                    ChannelType.Text => new TextChannel(),
                    ChannelType.Voice => new VoiceChannel(),
                    _ => throw new InvalidOperationException("Unsupported channel type.")
                };

                channel.Name = request.ChannelName;
                channel.Icon = null;
                channel.Position = categoryInfo.NextPosition;
                channel.RealmId = categoryInfo.Category.RealmId;
                channel.CategoryId = categoryInfo.Category.Id;
                channel.Category = categoryInfo.Category;

                categoryInfo.Category.Channels.Add(channel);
                await _categoryRepository.SaveChangesAsync();

                return new CreateChannelResponse
                {
                    ChannelId = channel.Id,
                    Status = ResponseStatus.Success
                };
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to create channel in realm {RealmId}, category {CategoryId}, for user {UserId}",
                    request.RealmId,
                    request.CategoryId,
                    userId);

                return new CreateChannelResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }
    }
}
