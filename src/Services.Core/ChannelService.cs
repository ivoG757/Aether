using Aether.Data.Models;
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
        public ChannelService(
            ICategoryRepository categoryRepository,
            ILogger<ChannelService> logger)
        {
            _categoryRepository = categoryRepository;
            _logger = logger;
        }
        public async Task<CreateChannelResponse> CreateChannelAsync(CreateChannelRequest request, string userId)
        {
            if (!AttributeValidator.IsValid(request, out var errors))
            {
                _logger.LogWarning("Invalid channel creation request: {Errors}",
                    string.Join("; ", errors.Select(error => error.ErrorMessage)));
                return new CreateChannelResponse()
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            if(string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("Invalid channel creation request: User ID is null or empty");
                return new CreateChannelResponse()
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            Category? category = null;
            try
            {
                category = await _categoryRepository.All()
                    .Where(c =>
                        c.Id == request.CategoryId &&
                        c.RealmId == request.RealmId &&
                        c.Realm.OwnerId == userId) // TODO: add checks for permissions
                    .Include(c => c.TextChannels)
                    .Include(c => c.VoiceChannels)
                    .AsSplitQuery()
                    .FirstOrDefaultAsync();
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Error occurred while fetching category for channel creation.");

                return new CreateChannelResponse()
                {
                    Status = ResponseStatus.GeneralError
                };
            }

            if(category is null)
            {
                _logger.LogWarning("Invalid channel creation request: Category not found for RealmId {RealmId} and CategoryId {CategoryId}", request.RealmId, request.CategoryId);

                return new CreateChannelResponse()
                {
                    Status = ResponseStatus.NotFound
                };
            }

            int nextPosition = category.TextChannels
                .Select(channel => channel.Position)
                .Concat(category.VoiceChannels.Select(channel => channel.Position))
                .DefaultIfEmpty(-1)
                .Max() + 1;

            string channelName = request.ChannelName.Trim();

            TextChannel? createdTextChannel = null;
            VoiceChannel? createdVoiceChannel = null;

            switch (request.ChannelType)
            {
                case ChannelType.Text:
                    createdTextChannel = new TextChannel
                    {
                        Name = channelName,
                        Icon = null,
                        Position = nextPosition
                    };

                    category.TextChannels.Add(createdTextChannel);
                    break;

                case ChannelType.Voice:
                    createdVoiceChannel = new VoiceChannel
                    {
                        Name = channelName,
                        Icon = null,
                        Position = nextPosition
                    };

                    category.VoiceChannels.Add(createdVoiceChannel);
                    break;

                default: 
                    return new CreateChannelResponse
                    {
                        Status = ResponseStatus.InvalidRequest
                    };
            }

            await _categoryRepository.SaveChangesAsync();

            Guid channelId = createdTextChannel?.Id
                ?? createdVoiceChannel?.Id
                ?? throw new InvalidOperationException("The channel was not created.");

            return new CreateChannelResponse
            {
                ChannelId = channelId,
                Status = ResponseStatus.Success
            };
        }
    }
}
