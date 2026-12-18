using Aether.Data.Models;
using Aether.Data.Models.Constants;
using Aether.Data.Models.Enums;
using Aether.Data.Common.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Common.Validation;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Request;
using Aether.Services.Core.Data.Realm.Response;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aether.Services.Core
{
    public class RealmService : IRealmService
    {
        private readonly ILogger<RealmService> _logger;
        private readonly IRealmRepository _realmRepository;
        private readonly IRealmUserRoleRepository _realmUserRoleRepository;
        private readonly IChannelRepository _channelRepository;
        private readonly IPermissionService _permissionService;
        private readonly IUserRepository _userRepository;
        public RealmService(IRealmRepository repository,
            IRealmUserRoleRepository realmUserRoleRepository,
            IUserRepository userRepository,
            IPermissionService permissionService,
            IChannelRepository channelRepository,
            ILogger<RealmService> logger)
        {
            _realmRepository = repository;
            _channelRepository = channelRepository;
            _permissionService = permissionService;
            _userRepository = userRepository;
            _realmUserRoleRepository = realmUserRoleRepository;
            _logger = logger;
        }
        public async Task<CreateRealmResponse> CreateAsync(CreateRealmRequest request, string userId)
        {

            if (!AttributeValidator.IsValid(request, out var errors))
            {
                _logger.LogWarning("Invalid realm creation request: {Errors}",
                    string.Join("; ", errors.Select(error => error.ErrorMessage)));

                return new CreateRealmResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            UserRepositoryStatus userStatus = await _userRepository.GetActiveUserStatusAsync(userId);
            if (userStatus != UserRepositoryStatus.Success)
            {
                return new CreateRealmResponse
                {
                    Status = userStatus == UserRepositoryStatus.GeneralError
                        ? ResponseStatus.GeneralError
                        : ResponseStatus.InvalidRequest
                };
            }

            Realm realm = new()
            {
                Id = Guid.NewGuid(),
                Name = request.RealmName,
                Description = request.Description?.Trim(),
                Icon = request.Icon,
                CreatedAt = DateTime.UtcNow,
                OwnerId = userId,
                InviteCode = Guid.NewGuid().ToString("N"),
                IsPublic = request.IsPublic
            };

            Role memberRole = CreateDefaultMemberRole(realm);
            realm.Roles.Add(memberRole);

            RealmUser ownerMembership = new()
            {
                RealmId = realm.Id,
                Realm = realm,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };

            realm.Members.Add(ownerMembership);
            AddDefaultMemberRole(ownerMembership, memberRole);

            try
            {
                await _realmRepository.AddAsync(realm);
                await _realmRepository.SaveChangesAsync();
                return new CreateRealmResponse
                {
                    Status = ResponseStatus.Success,
                    RealmId = realm.Id
                };
            }

            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create realm for user {UserId}", userId);
                return new CreateRealmResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }

        public async Task<GetStructureResponse> GetStructureAsync(Guid realmId, string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new GetStructureResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                var visibleChannelIds = await _permissionService
                    .GetPermittedChannelIdsAsync(userId,realmId,RealmPermission.ViewChannel);

                Realm? realm = await _realmRepository
                    .AllAsNoTracking()
                    .AsSplitQuery()
                    .Include(r => r.Categories)
                    .ThenInclude(category => 
                        category.Channels.Where(channel => visibleChannelIds.Contains(channel.Id)))

                    .SingleOrDefaultAsync(r =>
                        r.Id == realmId &&
                        r.Members.Any(m =>
                            m.UserId == userId &&
                            !m.IsDeleted &&
                            !m.User.IsDeleted));

                if (realm == null)
                {
                    return new GetStructureResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                ResponseStatus categoryPermissionStatus = await _permissionService.CheckRealmPermissionAsync(
                    userId,
                    realmId,
                    RealmPermission.ManageCategories);

                ResponseStatus channelPermissionStatus = await _permissionService.CheckRealmPermissionAsync(
                    userId,
                    realmId,
                    RealmPermission.ManageChannels);

                ResponseStatus userPermissionStatus = await _permissionService.CheckRealmPermissionAsync(
                    userId,
                    realmId,
                    RealmPermission.ManageUsers);

                return new GetStructureResponse
                {
                    RealmId = realm.Id,
                    Status = ResponseStatus.Success,
                    Name = realm.Name,
                    Icon = realm.Icon,
                    CanManageCategories = categoryPermissionStatus == ResponseStatus.Success,
                    CanManageChannels = channelPermissionStatus == ResponseStatus.Success,
                    InviteCode = userPermissionStatus == ResponseStatus.Success ? realm.InviteCode : null,
                    Categories = realm.Categories
                    .Select(category => new CategoryResponse
                    {
                        Id = category.Id,
                        Name = category.Name,
                        Position = category.Position,

                        TextChannelNavigationItems = category.Channels.OfType<TextChannel>()
                        .Select(c => new TextChannelNavigationItemResponse
                        {
                            Id = c.Id,
                            Name = c.Name,
                            Icon = c.Icon,
                            Position = c.Position
                        }).ToList(),

                        VoiceChannelNavigationItems = category.Channels.OfType<VoiceChannel>()
                        .Select(c => new VoiceChannelNavigationItemResponse
                        {
                            Id = c.Id,
                            Name = c.Name,
                            Icon = c.Icon,
                            Position = c.Position
                        }).ToList()
                    }).ToList()
                };
            }

            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve realm {RealmId} for user {UserId}", realmId, userId);

                return new GetStructureResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }

        public async Task<GetChannelChatResponse> GetChannelChatAsync(GetChannelChatRequest request, string userId)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                request.RealmId == Guid.Empty ||
                request.ChannelId == Guid.Empty)
            {
                return new GetChannelChatResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                IReadOnlyCollection<Guid> visibleChannelIds;

                if (request.ChannelId.HasValue)
                {
                    ResponseStatus permissionStatus = await _permissionService.CheckChannelPermissionAsync(
                        userId,
                        request.ChannelId.Value,
                        request.RealmId,
                        RealmPermission.ViewChannel);

                    if (permissionStatus != ResponseStatus.Success)
                    {
                        return new GetChannelChatResponse
                        {
                            Status = permissionStatus
                        };
                    }

                    visibleChannelIds = new[] { request.ChannelId.Value };
                }
                else
                {
                    visibleChannelIds = await _permissionService.GetPermittedChannelIdsAsync(
                        userId,
                        request.RealmId,
                        RealmPermission.ViewChannel);
                }

                var result = await _realmRepository
                    .AllAsNoTracking()
                    .Where(realm => realm.Id == request.RealmId &&
                        realm.Members.Any(member =>
                            member.UserId == userId &&
                            !member.IsDeleted &&
                            !member.User.IsDeleted))
                    .Select(realm => new
                    {
                        Channel = realm.Categories
                            .SelectMany(category => category.Channels.OfType<TextChannel>())
                            .Where(channel => visibleChannelIds.Contains(channel.Id))
                            .OrderBy(channel => channel.Category.Position)
                            .ThenBy(channel => channel.Position)
                            .Select(channel => new
                            {
                                channel.Id,
                                channel.Name
                            })
                            .FirstOrDefault()
                    })
                    .SingleOrDefaultAsync();

                if (result is null)
                {
                    return new GetChannelChatResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                if (result.Channel is null && request.ChannelId.HasValue)
                {
                    return new GetChannelChatResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                return new GetChannelChatResponse
                {
                    Status = ResponseStatus.Success,
                    ChannelId = result.Channel?.Id,
                    ChannelName = result.Channel?.Name
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unable to load chat for realm {RealmId}, channel {ChannelId}, user {UserId}",
                    request.RealmId, request.ChannelId, userId);

                return new GetChannelChatResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }

        public async Task<GetRealmInvitePreviewResponse> GetInvitePreviewAsync(string code, string userId)
        {
            code = code?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(userId))
            {
                return new GetRealmInvitePreviewResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                UserRepositoryStatus userStatus = await _userRepository.GetActiveUserStatusAsync(userId);
                if (userStatus != UserRepositoryStatus.Success)
                {
                    return new GetRealmInvitePreviewResponse
                    {
                        Status = userStatus == UserRepositoryStatus.GeneralError
                            ? ResponseStatus.GeneralError
                            : ResponseStatus.NotFound
                    };
                }

                var realm = await _realmRepository
                    .AllAsNoTracking()
                    .Where(realm => realm.InviteCode == code)
                    .Select(realm => new
                    {
                        realm.Name
                    })
                    .SingleOrDefaultAsync();

                if (realm is null)
                {
                    return new GetRealmInvitePreviewResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                return new GetRealmInvitePreviewResponse
                {
                    Status = ResponseStatus.Success,
                    RealmName = realm.Name
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to preview invite code for user {UserId}", userId);

                return new GetRealmInvitePreviewResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }

        public async Task<JoinRealmResponse> JoinByInviteCodeAsync(string code, string userId) //TODO: when adding ban for members the rejoin must return forbidden
        {
            code = code?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(userId))
            {
                return new JoinRealmResponse
                {
                    Status = ResponseStatus.InvalidRequest
                };
            }

            try
            {
                UserRepositoryStatus userStatus = await _userRepository.GetActiveUserStatusAsync(userId);
                if (userStatus != UserRepositoryStatus.Success)
                {
                    return new JoinRealmResponse
                    {
                        Status = userStatus == UserRepositoryStatus.GeneralError
                            ? ResponseStatus.GeneralError
                            : ResponseStatus.NotFound
                    };
                }

                Realm? realm = await _realmRepository
                    .All()
                    .AsSplitQuery()
                    .Include(realm => realm.Roles)
                    .Include(realm => realm.Members)
                    .ThenInclude(membership => membership.Roles)
                    .SingleOrDefaultAsync(realm => realm.InviteCode == code);

                if (realm is null)
                {
                    return new JoinRealmResponse
                    {
                        Status = ResponseStatus.NotFound
                    };
                }

                Role memberRole = GetOrCreateDefaultMemberRole(realm);

                RealmUser? membership = realm.Members
                    .SingleOrDefault(membership => membership.UserId == userId);

                if (membership is not null && !membership.IsDeleted)
                {
                    if (AddDefaultMemberRole(membership, memberRole))
                    {
                        await _realmRepository.SaveChangesAsync();
                    }

                    return new JoinRealmResponse
                    {
                        Status = ResponseStatus.Success,
                        RealmId = realm.Id
                    };
                }

                if (membership is null)
                {
                    membership = new RealmUser
                    {
                        RealmId = realm.Id,
                        Realm = realm,
                        UserId = userId,
                        JoinedAt = DateTime.UtcNow
                    };
                    realm.Members.Add(membership);
                }
                else
                {
                    // A returning member keeps the default role but does not regain old custom roles.
                    await _realmUserRoleRepository
                        .All()
                        .Where(assignment =>
                            assignment.RealmId == realm.Id &&
                            assignment.UserId == userId &&
                            assignment.RoleId != memberRole.Id)
                        .ExecuteDeleteAsync();

                    membership.IsDeleted = false;
                    membership.JoinedAt = DateTime.UtcNow;
                }

                AddDefaultMemberRole(membership, memberRole);

                await _realmRepository.SaveChangesAsync();

                return new JoinRealmResponse
                {
                    Status = ResponseStatus.Success,
                    RealmId = realm.Id
                };
            }
            catch (DbUpdateException exception)
            {
                string affectedEntries = exception is DbUpdateConcurrencyException concurrencyException
                    ? string.Join(", ", concurrencyException.Entries.Select(entry =>
                        $"{entry.Metadata.ClrType.Name} ({entry.State})"))
                    : "Not available for this database error";

                _logger.LogWarning(exception,
                    "Database write conflict while user {UserId} joined with invite code. Affected entries: {AffectedEntries}",
                    userId,
                    affectedEntries);

                try
                {
                    // A second join request may have completed the membership while this one was saving.
                    Guid? joinedRealmId = await _realmRepository
                        .AllAsNoTracking()
                        .Where(realm => realm.InviteCode == code &&
                            realm.Members.Any(membership =>
                                membership.UserId == userId &&
                                !membership.IsDeleted &&
                                !membership.User.IsDeleted))
                        .Select(realm => (Guid?)realm.Id)
                        .SingleOrDefaultAsync();

                    if (joinedRealmId.HasValue)
                    {
                        return new JoinRealmResponse
                        {
                            Status = ResponseStatus.Success,
                            RealmId = joinedRealmId.Value
                        };
                    }
                }
                catch (Exception refreshException)
                {
                    _logger.LogError(refreshException,
                        "Could not verify membership after a concurrent join for user {UserId}",
                        userId);
                }

                return new JoinRealmResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to join realm with invite code for user {UserId}", userId);

                return new JoinRealmResponse
                {
                    Status = ResponseStatus.GeneralError
                };
            }
        }

        private static Role GetOrCreateDefaultMemberRole(Realm realm)
        {
            Role? role = realm.Roles.FirstOrDefault(role =>
                string.Equals(role.Name, RealmRoleDefaults.MemberName, StringComparison.OrdinalIgnoreCase));

            if (role is not null)
            {
                return role;
            }

            role = CreateDefaultMemberRole(realm);
            realm.Roles.Add(role);
            return role;
        }

        private static Role CreateDefaultMemberRole(Realm realm)
        {
            return new Role
            {
                Id = Guid.NewGuid(),
                RealmId = realm.Id,
                Realm = realm,
                Name = RealmRoleDefaults.MemberName,
                Description = RealmRoleDefaults.MemberDescription,
                HexColor = RealmRoleDefaults.MemberHexColor,
                Permissions = RealmRoleDefaults.MemberPermissions
            };
        }

        private static bool AddDefaultMemberRole(RealmUser membership, Role role)
        {
            if (membership.Roles.Any(assignment => assignment.RoleId == role.Id))
            {
                return false;
            }

            membership.Roles.Add(new RealmUserRole
            {
                RealmId = membership.RealmId,
                UserId = membership.UserId,
                RoleId = role.Id,
                Membership = membership,
                Role = role
            });

            return true;
        }
    }
}
