using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.GCommon.Display;
using Aether.GCommon.Pagination;

using Aether.Services.Common.Validation;

using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Message.Request;
using Aether.Services.Core.Data.Message.Response;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aether.Services.Core
{
    public class MessageService : IMessageService
    {
        private readonly IMessageRepository _messageRepository;
        private readonly IChannelRepository _channelRepository;
        private readonly IPermissionService _permissionService;
        private readonly ILogger<MessageService> _logger;

        public MessageService(
            IMessageRepository messageRepository,
            IChannelRepository channelRepository,
            IPermissionService permissionService,
            ILogger<MessageService> logger)
        {
            _logger = logger;
            _permissionService = permissionService;
            _channelRepository = channelRepository;
            _messageRepository = messageRepository;
        }
        public async Task<GetChannelMessagesResponse> GetMessagesForChannelAsync(
            GetChannelMessagesRequest request, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                request.RealmId == Guid.Empty ||
                request.ChannelId == Guid.Empty ||
                request.Skip < 0 || request.Take < 1)
            {
                return new GetChannelMessagesResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            int take = Math.Min(request.Take, PaginationConstants.MaximumMessagePageSize);

            try
            {
                ResponseStatus status = await _permissionService.CheckChannelPermissionAsync(userId, request.ChannelId, request.RealmId, RealmPermission.ViewChannel);

                if(status != ResponseStatus.Success)
                {
                    return new GetChannelMessagesResponse
                    {
                        Status = status
                    };
                }

                IQueryable<TextChannel> channels = _channelRepository
                    .AllAsNoTracking()
                    .OfType<TextChannel>()
                    .Where(channel =>
                    channel.Category.RealmId == request.RealmId &&
                    channel.Id == request.ChannelId &&
                    channel.Category.Realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted && !member.User.IsDeleted));

                GetChannelMessagesResponse? response = await channels
                    .Select(channel => new GetChannelMessagesResponse
                    {
                        Status = ResponseStatus.Success,
                        Messages = channel.Messages
                        .OrderByDescending(m => m.CreatedAt)
                        .ThenByDescending(m => m.Id)
                        .Skip(request.Skip)
                        .Take(take)
                        .Select(m => new MessageResponse
                        {
                            Id = m.Id,
                            SenderId = m.UserId,
                            SenderName = m.User.IsDeleted ? UserDisplayConstants.DeletedUserName : m.User.UserName!,
                            SenderIcon = m.User.IsDeleted ? null : m.User.ProfilePicture,
                            Text = m.Text,
                            AttachmentUrl = m.AttachmentUrl,
                            CreatedAt = m.CreatedAt
                        })
                        .ToList()
                    }).FirstOrDefaultAsync();

                if (response == null)
                {
                    return new GetChannelMessagesResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                return response;
            }

            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to load messages for channel in realm: {RealmId}, channel {ChannelId}, user {UserId}",
                    request.RealmId,
                    request.ChannelId,
                    userId);

                return new GetChannelMessagesResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }
        public async Task<CreateMessageForChannelResponse> CreateMessageForChannelAsync(
            CreateMessageForChannelRequest request, string userId)
        {
            if (request.RealmId == Guid.Empty || request.ChannelId == Guid.Empty)
            {
                return new CreateMessageForChannelResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            if(!AttributeValidator.IsValid(request, out var errors))
            {
                return new CreateMessageForChannelResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                return new CreateMessageForChannelResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                ResponseStatus status = await _permissionService.CheckChannelPermissionAsync(userId, request.ChannelId, request.RealmId, RealmPermission.SendMessages);

                if (status != ResponseStatus.Success)
                {
                    return new CreateMessageForChannelResponse
                    {
                        Status = status
                    };
                }

                var currentUser = await _channelRepository
                    .AllAsNoTracking()
                    .OfType<TextChannel>()
                    .Where(c => 
                    c.Id == request.ChannelId &&
                    c.Category.RealmId == request.RealmId)
                    .SelectMany(c => c.Category.Realm.Members)
                    .Where(m =>
                    m.UserId == userId &&
                    !m.IsDeleted &&
                    !m.User.IsDeleted)
                    .Select(m => new
                    {
                        SenderName = m.User.UserName!,
                        SenderIcon = m.User.ProfilePicture
                    })
                    .SingleOrDefaultAsync();

                if (currentUser == null)
                {
                    return new CreateMessageForChannelResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                var message = new Message
                {
                    Type = MessageType.Text,
                    Text = request.Text?.Trim(),
                    CreatedAt = DateTime.UtcNow,
                    TextChannelId = request.ChannelId,
                    UserId = userId
                };

                await _messageRepository.AddAsync(message);
                await _messageRepository.SaveChangesAsync();

                return new CreateMessageForChannelResponse
                {
                    Status = ResponseStatus.Success,
                    MessageId = message.Id,
                    Text = message.Text,
                    CreatedAt = message.CreatedAt,
                    ProfilePic = currentUser.SenderIcon,
                    Username = currentUser.SenderName
                };
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to create message in realm {RealmId}, channel {ChannelId}, for user {UserId}",
                    request.RealmId,
                    request.ChannelId,
                    userId);

                return new CreateMessageForChannelResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }
    }
}
