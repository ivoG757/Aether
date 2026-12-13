using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;

using Aether.Services.Core.Data;

using Moq;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class PermissionServiceTests
    {
        private Mock<IRealmRepository> realmRepositoryMock = null!;
        private PermissionService permissionService = null!;

        [SetUp]
        public void SetUp()
        {
            this.realmRepositoryMock = new Mock<IRealmRepository>(MockBehavior.Strict);
            this.permissionService = new PermissionService(this.realmRepositoryMock.Object);
        }

        [TestCase("")]
        [TestCase("   ")]
        public async Task CheckRealmPermissionAsync_BlankUserId_ReturnsInvalidRequest(string userId)
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.InvalidRequest));
            this.realmRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);
        }

        [Test]
        public async Task CheckRealmPermissionAsync_EmptyRealmId_ReturnsInvalidRequest()
        {
            // Arrange
            const string userId = "user-1";

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                Guid.Empty,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.InvalidRequest));
            this.realmRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);
        }

        [Test]
        public async Task CheckRealmPermissionAsync_NoPermissionRequested_ReturnsInvalidRequest()
        {
            // Arrange
            const string userId = "user-1";

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                Guid.NewGuid(),
                RealmPermission.None);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.InvalidRequest));
            this.realmRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);
        }

        [Test]
        public async Task CheckRealmPermissionAsync_RealmDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "user-1";
            this.SetupRealmQuery();

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
            this.realmRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Once);
        }

        [Test]
        public async Task CheckRealmPermissionAsync_UserIsNotRealmMember_ReturnsNotFound()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "user-1";
            Realm realm = CreateRealm(
                realmId,
                ownerId: "owner-1",
                CreateMembership("someone-else"));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_MembershipIsSoftDeleted_ReturnsNotFound()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "user-1";
            Realm realm = CreateRealm(
                realmId,
                ownerId: "owner-1",
                CreateMembership(userId, isDeleted: true, rolePermissions: new[] { RealmPermission.ManageCategories }));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_UserIsSoftDeleted_ReturnsNotFound()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "user-1";
            Realm realm = CreateRealm(
                realmId,
                ownerId: "owner-1",
                CreateMembership(userId, userIsDeleted: true, rolePermissions: new[] { RealmPermission.ManageCategories }));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_ActiveOwner_ReturnsSuccess()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "owner-1";
            Realm realm = CreateRealm(realmId, userId, CreateMembership(userId));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_ActiveMemberHasRequestedPermission_ReturnsSuccess()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "member-1";
            Realm realm = CreateRealm(
                realmId,
                ownerId: "owner-1",
                CreateMembership(userId, rolePermissions: new[] { RealmPermission.ManageCategories }));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_ActiveMemberHasAdministratorRole_ReturnsSuccess()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "member-1";
            Realm realm = CreateRealm(
                realmId,
                ownerId: "owner-1",
                CreateMembership(userId, rolePermissions: new[] { RealmPermission.Administrator }));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_ActiveMemberLacksRequestedPermission_ReturnsForbidden()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "member-1";
            Realm realm = CreateRealm(
                realmId,
                ownerId: "owner-1",
                CreateMembership(userId, rolePermissions: new[] { RealmPermission.ViewChannel }));
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.Forbidden));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_OwnerWithoutActiveMembership_ReturnsNotFound()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();
            const string userId = "owner-1";
            Realm realm = CreateRealm(realmId, userId);
            this.SetupRealmQuery(realm);

            // Act
            ResponseStatus result = await this.permissionService.CheckRealmPermissionAsync(
                userId,
                realmId,
                RealmPermission.ManageCategories);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        private void SetupRealmQuery(params Realm[] realms)
        {
            IQueryable<Realm> query = realms.ToList().BuildMock();
            this.realmRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(query);
        }

        private static Realm CreateRealm(Guid realmId, string ownerId, params RealmUser[] members)
        {
            var realm = new Realm
            {
                Id = realmId,
                OwnerId = ownerId,
                Members = members.ToList()
            };

            foreach (RealmUser member in realm.Members)
            {
                member.RealmId = realmId;
                member.Realm = realm;

                foreach (RealmUserRole assignment in member.Roles)
                {
                    assignment.RealmId = realmId;
                    assignment.UserId = member.UserId;
                    assignment.Membership = member;
                    assignment.Role.RealmId = realmId;
                }
            }

            return realm;
        }

        private static RealmUser CreateMembership(
            string userId,
            bool isDeleted = false,
            bool userIsDeleted = false,
            params RealmPermission[] rolePermissions)
        {
            var member = new RealmUser
            {
                UserId = userId,
                User = new ApplicationUser
                {
                    Id = userId,
                    IsDeleted = userIsDeleted
                },
                IsDeleted = isDeleted
            };

            foreach (RealmPermission permissions in rolePermissions)
            {
                var role = new Role
                {
                    Id = Guid.NewGuid(),
                    Permissions = permissions
                };

                member.Roles.Add(new RealmUserRole
                {
                    UserId = userId,
                    RoleId = role.Id,
                    Membership = member,
                    Role = role
                });
            }

            return member;
        }
    }
}