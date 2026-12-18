using Aether.Data.Common.Enums;
using Aether.Data.Models;
using Aether.Data.Models.Constants;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.Realm.Response;
using Microsoft.Extensions.Logging;
using MockQueryable;
using Moq;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class RealmServiceJoinByInviteCodeUnitTests
    {
        private Mock<IRealmRepository> realmRepositoryMock = null!;
        private Mock<IRealmUserRoleRepository> realmUserRoleRepositoryMock = null!;
        private Mock<IUserRepository> userRepositoryMock = null!;
        private Mock<IPermissionService> permissionServiceMock = null!;
        private Mock<IChannelRepository> channelRepositoryMock = null!;
        private Mock<ILogger<RealmService>> loggerMock = null!;
        private RealmService realmService = null!;

        [SetUp]
        public void SetUp()
        {
            this.realmRepositoryMock = new Mock<IRealmRepository>(MockBehavior.Strict);
            this.realmUserRoleRepositoryMock = new Mock<IRealmUserRoleRepository>(MockBehavior.Strict);
            this.userRepositoryMock = new Mock<IUserRepository>(MockBehavior.Strict);
            this.permissionServiceMock = new Mock<IPermissionService>(MockBehavior.Strict);
            this.channelRepositoryMock = new Mock<IChannelRepository>(MockBehavior.Strict);
            this.loggerMock = new Mock<ILogger<RealmService>>();

            this.realmService = new RealmService(
                this.realmRepositoryMock.Object,
                this.realmUserRoleRepositoryMock.Object,
                this.userRepositoryMock.Object,
                this.permissionServiceMock.Object,
                this.channelRepositoryMock.Object,
                this.loggerMock.Object);
        }

        [Test]
        public async Task JoinByInviteCodeAsync_InvalidCode_ReturnsInvalidRequestWithoutQueryingRepositories()
        {
            // Act
            JoinRealmResponse result = await this.realmService.JoinByInviteCodeAsync("  ", "user-1");

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidRequest));
            this.userRepositoryMock.Verify(repository => repository.GetActiveUserStatusAsync(It.IsAny<string>()), Times.Never);
            this.realmRepositoryMock.Verify(repository => repository.All(), Times.Never);
        }

        [TestCase(UserRepositoryStatus.NotFound, ResponseStatus.NotFound)]
        [TestCase(UserRepositoryStatus.GeneralError, ResponseStatus.GeneralError)]
        public async Task JoinByInviteCodeAsync_UserRepositoryDoesNotReturnSuccess_MapsStatusAndDoesNotQueryRealm(
            UserRepositoryStatus userStatus,
            ResponseStatus expectedStatus)
        {
            // Arrange
            const string userId = "user-1";
            this.userRepositoryMock
                .Setup(repository => repository.GetActiveUserStatusAsync(userId))
                .ReturnsAsync(userStatus);

            // Act
            JoinRealmResponse result = await this.realmService.JoinByInviteCodeAsync("invite-code", userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(expectedStatus));
            this.realmRepositoryMock.Verify(repository => repository.All(), Times.Never);
            this.realmRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task JoinByInviteCodeAsync_InviteDoesNotExist_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            const string userId = "user-1";
            this.userRepositoryMock
                .Setup(repository => repository.GetActiveUserStatusAsync(userId))
                .ReturnsAsync(UserRepositoryStatus.Success);

            this.realmRepositoryMock
                .Setup(repository => repository.All())
                .Returns(new List<Realm>().BuildMock());

            // Act
            JoinRealmResponse result = await this.realmService.JoinByInviteCodeAsync("missing-invite", userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            this.realmRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task JoinByInviteCodeAsync_FirstTimeMember_AddsMembershipAndDefaultRole()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string inviteCode = "valid-invite";
            const string userId = "user-1";

            var realm = new Realm
            {
                Id = realmId,
                Name = "Test realm",
                InviteCode = inviteCode
            };

            this.userRepositoryMock
                .Setup(repository => repository.GetActiveUserStatusAsync(userId))
                .ReturnsAsync(UserRepositoryStatus.Success);

            this.realmRepositoryMock
                .Setup(repository => repository.All())
                .Returns(new List<Realm> { realm }.BuildMock());

            this.realmRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ReturnsAsync(1);

            // Act
            JoinRealmResponse result = await this.realmService.JoinByInviteCodeAsync($"  {inviteCode}  ", userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(result.RealmId, Is.EqualTo(realmId));
            Assert.That(realm.Members, Has.Count.EqualTo(1));
            Assert.That(realm.Roles, Has.Count.EqualTo(1));

            RealmUser membership = realm.Members.Single();
            Role memberRole = realm.Roles.Single();
            RealmUserRole roleAssignment = membership.Roles.Single();

            Assert.Multiple(() =>
            {
                Assert.That(membership.UserId, Is.EqualTo(userId));
                Assert.That(membership.RealmId, Is.EqualTo(realmId));
                Assert.That(membership.IsDeleted, Is.False);
                Assert.That(membership.JoinedAt, Is.Not.EqualTo(default(DateTime)));
                Assert.That(memberRole.Name, Is.EqualTo(RealmRoleDefaults.MemberName));
                Assert.That(memberRole.Permissions, Is.EqualTo(RealmRoleDefaults.MemberPermissions));
                Assert.That(roleAssignment.RealmId, Is.EqualTo(realmId));
                Assert.That(roleAssignment.UserId, Is.EqualTo(userId));
                Assert.That(roleAssignment.RoleId, Is.EqualTo(memberRole.Id));
                Assert.That(roleAssignment.Membership, Is.SameAs(membership));
                Assert.That(roleAssignment.Role, Is.SameAs(memberRole));
            });

            this.realmRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
            this.realmUserRoleRepositoryMock.Verify(repository => repository.All(), Times.Never);
        }

        [Test]
        public async Task JoinByInviteCodeAsync_ActiveMemberAlreadyHasDefaultRole_DoesNotAddDuplicateOrSave()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string inviteCode = "valid-invite";
            const string userId = "user-1";

            var realm = new Realm
            {
                Id = realmId,
                Name = "Test realm",
                InviteCode = inviteCode
            };

            var memberRole = new Role
            {
                Id = Guid.NewGuid(),
                RealmId = realmId,
                Realm = realm,
                Name = RealmRoleDefaults.MemberName,
                Description = RealmRoleDefaults.MemberDescription,
                HexColor = RealmRoleDefaults.MemberHexColor,
                Permissions = RealmRoleDefaults.MemberPermissions
            };

            var membership = new RealmUser
            {
                RealmId = realmId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };

            var assignment = new RealmUserRole
            {
                RealmId = realmId,
                UserId = userId,
                RoleId = memberRole.Id,
                Membership = membership,
                Role = memberRole
            };

            memberRole.RealmUsers.Add(assignment);
            membership.Roles.Add(assignment);
            realm.Roles.Add(memberRole);
            realm.Members.Add(membership);

            this.userRepositoryMock
                .Setup(repository => repository.GetActiveUserStatusAsync(userId))
                .ReturnsAsync(UserRepositoryStatus.Success);

            this.realmRepositoryMock
                .Setup(repository => repository.All())
                .Returns(new List<Realm> { realm }.BuildMock());

            // Act
            JoinRealmResponse result = await this.realmService.JoinByInviteCodeAsync(inviteCode, userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(membership.Roles, Has.Count.EqualTo(1));
            this.realmRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
            this.realmUserRoleRepositoryMock.Verify(repository => repository.All(), Times.Never);
        }
    }
}
