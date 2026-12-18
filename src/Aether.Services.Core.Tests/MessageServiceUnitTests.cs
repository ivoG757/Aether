using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.GCommon.Display;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Message.Request;
using Aether.Services.Core.Data.Message.Response;
using Microsoft.Extensions.Logging;
using MockQueryable;
using Moq;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class MessageServiceUnitTests
    {
        private Mock<IMessageRepository> messageRepositoryMock = null!;
        private Mock<IChannelRepository> channelRepositoryMock = null!;
        private Mock<IPermissionService> permissionServiceMock = null!;
        private Mock<ILogger<MessageService>> loggerMock = null!;
        private MessageService messageService = null!;

        [SetUp]
        public void SetUp()
        {
            this.messageRepositoryMock = new Mock<IMessageRepository>(MockBehavior.Strict);
            this.channelRepositoryMock = new Mock<IChannelRepository>(MockBehavior.Strict);
            this.permissionServiceMock = new Mock<IPermissionService>(MockBehavior.Strict);
            this.loggerMock = new Mock<ILogger<MessageService>>();

            this.messageService = new MessageService(
                this.messageRepositoryMock.Object,
                this.channelRepositoryMock.Object,
                this.permissionServiceMock.Object,
                this.loggerMock.Object);
        }

        [Test]
        public async Task CreateMessageForChannelAsync_InvalidRequest_ReturnsInvalidRequestWithoutCheckingPermission()
        {
            // Arrange
            var request = new CreateMessageForChannelRequest
            {
                RealmId = Guid.NewGuid(),
                ChannelId = Guid.NewGuid(),
                Text = string.Empty
            };

            // Act
            var result = await this.messageService.CreateMessageForChannelAsync(request, "user-1");

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidRequest));
            this.permissionServiceMock.Verify(
                service => service.CheckChannelPermissionAsync(
                    It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<RealmPermission>()),
                Times.Never);
            this.messageRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Message>()), Times.Never);
        }

        [Test]
        public async Task CreateMessageForChannelAsync_PermissionDenied_DoesNotLoadChannelOrSaveMessage()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.SendMessages))
                .ReturnsAsync(ResponseStatus.Forbidden);

            // Act
            var result = await this.messageService.CreateMessageForChannelAsync(
                ValidRequest(realmId, channelId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            this.channelRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);
            this.messageRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Message>()), Times.Never);
            this.messageRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task CreateMessageForChannelAsync_MembershipOrUserIsDeleted_ReturnsNotFoundWithoutSaving(
            bool membershipIsDeleted,
            bool userIsDeleted)
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.SendMessages))
                .ReturnsAsync(ResponseStatus.Success);

            var membership = CreateMembership(userId, membershipIsDeleted, userIsDeleted);
            IQueryable<BaseChannel> channels = CreateChannelQuery(realmId, channelId, membership);

            this.channelRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(channels);

            // Act
            var result = await this.messageService.CreateMessageForChannelAsync(
                ValidRequest(realmId, channelId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            this.messageRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Message>()), Times.Never);
            this.messageRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateMessageForChannelAsync_ValidRequest_TrimsAndSavesMessage()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            Guid messageId = Guid.NewGuid();
            const string userId = "user-1";
            const string username = "AetherUser";
            const string profilePicture = "/images/profile.png";

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.SendMessages))
                .ReturnsAsync(ResponseStatus.Success);

            var membership = CreateMembership(userId, username, profilePicture);
            IQueryable<BaseChannel> channels = CreateChannelQuery(realmId, channelId, membership);

            this.channelRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(channels);

            Message? savedMessage = null;
            this.messageRepositoryMock
                .Setup(repository => repository.AddAsync(It.IsAny<Message>()))
                .Callback<Message>(message =>
                {
                    // EF assigns a Guid key when the entity is added; simulate that repository behavior.
                    message.Id = messageId;
                    savedMessage = message;
                })
                .Returns(Task.CompletedTask);

            this.messageRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ReturnsAsync(1);

            DateTime startedAt = DateTime.UtcNow;

            // Act
            var result = await this.messageService.CreateMessageForChannelAsync(
                ValidRequest(realmId, channelId, "  Hello Aether!  "), userId);

            DateTime finishedAt = DateTime.UtcNow;

            // Assert
            Assert.That(savedMessage, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
                Assert.That(result.MessageId, Is.EqualTo(messageId));
                Assert.That(result.Text, Is.EqualTo("Hello Aether!"));
                Assert.That(result.Username, Is.EqualTo(username));
                Assert.That(result.ProfilePic, Is.EqualTo(profilePicture));
                Assert.That(savedMessage!.Text, Is.EqualTo("Hello Aether!"));
                Assert.That(savedMessage.Type, Is.EqualTo(MessageType.Text));
                Assert.That(savedMessage.UserId, Is.EqualTo(userId));
                Assert.That(savedMessage.TextChannelId, Is.EqualTo(channelId));
                Assert.That(savedMessage.CreatedAt, Is.InRange(startedAt, finishedAt));
            });

            this.messageRepositoryMock.Verify(repository => repository.AddAsync(savedMessage!), Times.Once);
            this.messageRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateMessageForChannelAsync_WhitespaceOnlyText_ReturnsInvalidRequestWithoutCheckingPermission()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();

            var request = ValidRequest(realmId, channelId, "     "); // 5 whitespaces

            // Act
            var result = await this.messageService.CreateMessageForChannelAsync(
                request, "user-1");

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidRequest));

            this.permissionServiceMock.Verify(
                service => service.CheckChannelPermissionAsync(
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<RealmPermission>()),
                Times.Never);

            this.channelRepositoryMock.Verify(
                repository => repository.AllAsNoTracking(),
                Times.Never);

            this.messageRepositoryMock.Verify(
                repository => repository.AddAsync(It.IsAny<Message>()),
                Times.Never);
        }

        [Test]
        public async Task CreateMessageForChannelAsync_UserIsNotRealmMember_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.SendMessages))
                .ReturnsAsync(ResponseStatus.Success);

            // The realm has no memberships.
            IQueryable<BaseChannel> channels =
                CreateChannelQuery(realmId, channelId);

            this.channelRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(channels);

            // Act
            var result = await this.messageService.CreateMessageForChannelAsync(
                ValidRequest(realmId, channelId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));

            this.messageRepositoryMock.Verify(
                repository => repository.AddAsync(It.IsAny<Message>()),
                Times.Never);

            this.messageRepositoryMock.Verify(
                repository => repository.SaveChangesAsync(),
                Times.Never);
        }

        [TestCase(-1, 30)]
        [TestCase(0, 0)]
        public async Task GetMessagesForChannelAsync_InvalidPagination_ReturnsInvalidRequestWithoutCheckingPermission(
            int skip,
            int take)
        {
            // Arrange
            var request = new GetChannelMessagesRequest
            {
                RealmId = Guid.NewGuid(),
                ChannelId = Guid.NewGuid(),
                Skip = skip,
                Take = take
            };

            // Act
            GetChannelMessagesResponse result = await this.messageService
                .GetMessagesForChannelAsync(request, "user-1");

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidRequest));
            this.permissionServiceMock.Verify(
                service => service.CheckChannelPermissionAsync(
                    It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<RealmPermission>()),
                Times.Never);
            this.channelRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);
        }

        [Test]
        public async Task GetMessagesForChannelAsync_ViewPermissionDenied_DoesNotLoadMessages()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.ViewChannel))
                .ReturnsAsync(ResponseStatus.Forbidden);

            // Act
            GetChannelMessagesResponse result = await this.messageService.GetMessagesForChannelAsync(
                ValidGetRequest(realmId, channelId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            this.channelRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task GetMessagesForChannelAsync_MembershipOrUserIsDeleted_ReturnsNotFound(
            bool membershipIsDeleted,
            bool userIsDeleted)
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.ViewChannel))
                .ReturnsAsync(ResponseStatus.Success);

            RealmUser membership = CreateMembership(userId, membershipIsDeleted, userIsDeleted);
            this.channelRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(CreateChannelQuery(realmId, channelId, membership));

            // Act
            GetChannelMessagesResponse result = await this.messageService.GetMessagesForChannelAsync(
                ValidGetRequest(realmId, channelId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            Assert.That(result.Messages, Is.Empty);
        }

        [Test]
        public async Task GetMessagesForChannelAsync_ValidRequest_ReturnsRequestedMessagesInOrderAndHidesDeletedSender()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid channelId = Guid.NewGuid();
            const string userId = "user-1";
            DateTime now = DateTime.UtcNow;

            var activeUser = new ApplicationUser
            {
                Id = userId,
                UserName = "AetherUser",
                ProfilePicture = "/images/profile.png"
            };

            var deletedUser = new ApplicationUser
            {
                Id = "deleted-user",
                UserName = "OldName",
                ProfilePicture = "/images/old-profile.png",
                IsDeleted = true
            };

            var realm = new Realm
            {
                Id = realmId,
                Members = new List<RealmUser>
                {
                    new RealmUser { UserId = userId, User = activeUser }
                }
            };

            var category = new Category
            {
                RealmId = realmId,
                Realm = realm
            };

            var channel = new TextChannel
            {
                Id = channelId,
                RealmId = realmId,
                Category = category,
                Messages = new List<Message>
                {
                    CreateMessage(Guid.NewGuid(), channelId, activeUser, now.AddMinutes(-3), "oldest"),
                    CreateMessage(Guid.NewGuid(), channelId, activeUser, now.AddMinutes(-2), "middle"),
                    CreateMessage(Guid.NewGuid(), channelId, deletedUser, now.AddMinutes(-1), "deleted sender"),
                    CreateMessage(Guid.NewGuid(), channelId, activeUser, now, "latest")
                }
            };

            this.permissionServiceMock
                .Setup(service => service.CheckChannelPermissionAsync(
                    userId, channelId, realmId, RealmPermission.ViewChannel))
                .ReturnsAsync(ResponseStatus.Success);

            this.channelRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(new List<BaseChannel> { channel }.BuildMock());

            // Act: newest first, then skip the newest message and return the next two.
            GetChannelMessagesResponse result = await this.messageService.GetMessagesForChannelAsync(
                ValidGetRequest(realmId, channelId, skip: 1, take: 2), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(result.Messages, Has.Count.EqualTo(2));

            MessageResponse firstMessage = result.Messages.First();
            MessageResponse secondMessage = result.Messages.Last();

            Assert.Multiple(() =>
            {
                Assert.That(firstMessage.Text, Is.EqualTo("deleted sender"));
                Assert.That(firstMessage.SenderName, Is.EqualTo(UserDisplayConstants.DeletedUserName));
                Assert.That(firstMessage.SenderIcon, Is.Null);
                Assert.That(secondMessage.Text, Is.EqualTo("middle"));
                Assert.That(secondMessage.SenderName, Is.EqualTo("AetherUser"));
                Assert.That(secondMessage.SenderIcon, Is.EqualTo("/images/profile.png"));
            });
        }

        private static CreateMessageForChannelRequest ValidRequest(Guid realmId, Guid channelId, string text = "Hello Aether!")
        {
            return new CreateMessageForChannelRequest
            {
                RealmId = realmId,
                ChannelId = channelId,
                Text = text
            };
        }

        private static GetChannelMessagesRequest ValidGetRequest(
            Guid realmId,
            Guid channelId,
            int skip = 0,
            int take = 30)
        {
            return new GetChannelMessagesRequest
            {
                RealmId = realmId,
                ChannelId = channelId,
                Skip = skip,
                Take = take
            };
        }

        private static Message CreateMessage(
            Guid messageId,
            Guid channelId,
            ApplicationUser user,
            DateTime createdAt,
            string text)
        {
            return new Message
            {
                Id = messageId,
                Type = MessageType.Text,
                Text = text,
                TextChannelId = channelId,
                UserId = user.Id,
                User = user,
                CreatedAt = createdAt
            };
        }

        private static IQueryable<BaseChannel> CreateChannelQuery(
            Guid realmId,
            Guid channelId,
            params RealmUser[] members)
        {
            var realm = new Realm
            {
                Id = realmId,
                Members = members
            };

            var category = new Category
            {
                RealmId = realmId,
                Realm = realm
            };

            var channel = new TextChannel
            {
                Id = channelId,
                RealmId = realmId,
                Category = category
            };

            return new List<BaseChannel> { channel }.BuildMock();
        }

        private static RealmUser CreateMembership(
            string userId,
            bool membershipIsDeleted = false,
            bool userIsDeleted = false)
        {
            return CreateMembership(userId, "AetherUser", "/images/profile.png", membershipIsDeleted, userIsDeleted);
        }

        private static RealmUser CreateMembership(
            string userId,
            string username,
            string profilePicture,
            bool membershipIsDeleted = false,
            bool userIsDeleted = false)
        {
            var user = new ApplicationUser
            {
                Id = userId,
                UserName = username,
                ProfilePicture = profilePicture,
                IsDeleted = userIsDeleted
            };

            return new RealmUser
            {
                UserId = userId,
                User = user,
                IsDeleted = membershipIsDeleted
            };
        }
    }
}
