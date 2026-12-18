using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Channel;
using Aether.Services.Core.Data.Channel.Request;
using Microsoft.Extensions.Logging;
using MockQueryable;
using Moq;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class ChannelServiceUnitTests
    {
        private Mock<ICategoryRepository> categoryRepositoryMock = null!;
        private Mock<IPermissionService> permissionServiceMock = null!;
        private Mock<ILogger<ChannelService>> loggerMock = null!;
        private ChannelService channelService = null!;

        [SetUp]
        public void SetUp()
        {
            this.categoryRepositoryMock = new Mock<ICategoryRepository>(MockBehavior.Strict);

            this.permissionServiceMock = new Mock<IPermissionService>(MockBehavior.Strict);

            this.loggerMock = new Mock<ILogger<ChannelService>>();

            this.channelService = new ChannelService(
                this.categoryRepositoryMock.Object,
                this.permissionServiceMock.Object,
                this.loggerMock.Object);
        }

        [Test]
        public async Task CreateChannelAsync_InvalidRequest_ReturnsWithoutCheckingPermission()
        {
            // Arrange
            var request = ValidRequest(Guid.NewGuid(), Guid.NewGuid());
            request.ChannelName = "   "; //3

            // Act
            var result = await this.channelService.CreateChannelAsync(request, "user-1");

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidRequest));

            this.permissionServiceMock.Verify(
                service => service.CheckRealmPermissionAsync(
                    It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<RealmPermission>()), Times.Never);

            this.categoryRepositoryMock.Verify(repository => repository.All(), Times.Never);

            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateChannelAsync_PermissionDenied_DoesNotQueryCategoryOrSave()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid categoryId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageChannels))
                .ReturnsAsync(ResponseStatus.Forbidden);

            // Act
            var result = await this.channelService.CreateChannelAsync(
                ValidRequest(realmId, categoryId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            this.categoryRepositoryMock.Verify(repository => repository.All(), Times.Never);
            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateChannelAsync_CategoryIsNotInRealm_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            Guid requestedRealmId = Guid.NewGuid();
            Guid categoryId = Guid.NewGuid();
            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, requestedRealmId, RealmPermission.ManageChannels))
                .ReturnsAsync(ResponseStatus.Success);

            var category = new Category
            {
                Id = categoryId,
                RealmId = Guid.NewGuid(),
                Name = "Other realm category"
            };

            this.categoryRepositoryMock
                .Setup(repository => repository.All())
                .Returns(new List<Category> { category }.BuildMock());

            // Act
            var result = await this.channelService.CreateChannelAsync(
                ValidRequest(requestedRealmId, categoryId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [TestCase(ChannelType.Text, true)]
        [TestCase(ChannelType.Voice, false)]
        public async Task CreateChannelAsync_ValidRequest_CreatesRequestedChannelAtNextPosition(
            ChannelType channelType,
            bool expectTextChannel)
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid categoryId = Guid.NewGuid();
            const string userId = "user-1";

            var category = new Category
            {
                Id = categoryId,
                RealmId = realmId,
                Name = "General",
                Channels = new List<BaseChannel>
                {
                    new TextChannel { Position = 0 },
                    new VoiceChannel { Position = 3 }
                }
            };

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageChannels))
                .ReturnsAsync(ResponseStatus.Success);

            this.categoryRepositoryMock
                .Setup(repository => repository.All())
                .Returns(new List<Category> { category }.BuildMock());

            this.categoryRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ReturnsAsync(1);

            var request = ValidRequest(realmId, categoryId);
            request.ChannelType = channelType;
            request.ChannelName = "  general-chat  ";

            // Act
            var result = await this.channelService.CreateChannelAsync(request, userId);

            // Assert
            BaseChannel createdChannel = category.Channels.Single(channel => channel.Name == "general-chat");

            Assert.Multiple(() =>
            {
                Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
                Assert.That(createdChannel.Name, Is.EqualTo("general-chat"));
                Assert.That(createdChannel.Position, Is.EqualTo(4));
                Assert.That(createdChannel.RealmId, Is.EqualTo(realmId));
                Assert.That(createdChannel.CategoryId, Is.EqualTo(categoryId));
                Assert.That(createdChannel.Category, Is.SameAs(category));
            });

            if (expectTextChannel)
            {
                Assert.That(createdChannel, Is.TypeOf<TextChannel>());
            }
            else
            {
                Assert.That(createdChannel, Is.TypeOf<VoiceChannel>());
            }

            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateChannelAsync_SaveFails_ReturnsGeneralError()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            Guid categoryId = Guid.NewGuid();
            const string userId = "user-1";

            var category = new Category
            {
                Id = categoryId,
                RealmId = realmId,
                Name = "General"
            };

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageChannels))
                .ReturnsAsync(ResponseStatus.Success);

            this.categoryRepositoryMock
                .Setup(repository => repository.All())
                .Returns(new List<Category> { category }.BuildMock());

            this.categoryRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ThrowsAsync(new InvalidOperationException("Save failed"));

            // Act
            var result = await this.channelService.CreateChannelAsync(
                ValidRequest(realmId, categoryId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.GeneralError));
            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        private static CreateChannelRequest ValidRequest(Guid realmId, Guid categoryId)
        {
            return new CreateChannelRequest
            {
                RealmId = realmId,
                CategoryId = categoryId,
                ChannelType = ChannelType.Text,
                ChannelName = "general-chat"
            };
        }
    }
}
