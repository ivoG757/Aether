using Aether.Data;
using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories;
using Aether.Services.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class PermissionServiceIntegrationTests
    {
        [Test]
        public async Task CheckRealmPermissionAsync_WhenRealmIdIsEmpty_ReturnsInvalidRequest()
        {
            await using var database = await TestDatabase.CreateAsync();
            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                "user-1",
                Guid.Empty,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.InvalidRequest));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenOwnerHasNoRoles_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();

            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                ownerIsMember: true);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                scenario.Owner.Id,
                scenario.Realm.Id,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenMemberRoleHasPermission_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();

            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(RealmPermission.ManageCategories)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                scenario.Member.Id,
                scenario.Realm.Id,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenMemberHasAdministrator_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(RealmPermission.Administrator)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                scenario.Member.Id,
                scenario.Realm.Id,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenMemberLacksPermission_ReturnsForbidden()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(database.Context);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                scenario.Member.Id,
                scenario.Realm.Id,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.Forbidden));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenMembershipIsDeleted_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                membershipIsDeleted: true);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                scenario.Member.Id,
                scenario.Realm.Id,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenUserIsDeleted_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                memberIsDeleted: true);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                scenario.Member.Id,
                scenario.Realm.Id,
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckRealmPermissionAsync_WhenRealmDoesNotExist_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckRealmPermissionAsync(
                "user-1",
                Guid.NewGuid(),
                RealmPermission.ManageCategories);

            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenChannelIdIsEmpty_ReturnsInvalidRequest()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(database.Context);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                Guid.Empty,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.InvalidRequest));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenOwnerHasNoRoles_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                ownerIsMember: true);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Owner.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ManageChannels);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenAdministratorHasChannelDeny_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();

            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(
                        RealmPermission.Administrator,
                        DeniedPermissions: RealmPermission.ViewChannel)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenRoleHasRealmPermissionAndNoOverride_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();

            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(RealmPermission.ViewChannel)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenRoleExplicitlyAllowsPermission_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(
                        RealmPermission.None,
                        AllowedPermissions: RealmPermission.ViewChannel)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenChannelDeniesInheritedPermission_ReturnsForbidden()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(
                        RealmPermission.ViewChannel,
                        DeniedPermissions: RealmPermission.ViewChannel)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Forbidden));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenAnotherRoleExplicitlyAllowsPermission_ReturnsSuccess()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(
                        RealmPermission.None,
                        DeniedPermissions: RealmPermission.ViewChannel),
                    new RolePermissionSetup(
                        RealmPermission.None,
                        AllowedPermissions: RealmPermission.ViewChannel)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenMemberLacksPermission_ReturnsForbidden()
        {
            await using var database = await TestDatabase.CreateAsync();

            TestScenario scenario = await CreateScenarioAsync(database.Context);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Forbidden));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenUserIsNotRealmMember_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                includeMembership: false);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenMembershipIsDeleted_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                membershipIsDeleted: true);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenChannelDoesNotExist_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            TestScenario scenario = await CreateScenarioAsync(database.Context);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                Guid.NewGuid(),
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task CheckChannelPermissionAsync_WhenAnotherRoleDeniesInheritedPermission_ReturnsForbidden()
        {
            await using var database = await TestDatabase.CreateAsync();

            TestScenario scenario = await CreateScenarioAsync(
                database.Context,
                roleSetups:
                [
                    new RolePermissionSetup(RealmPermission.ViewChannel),
                    new RolePermissionSetup(
                        RealmPermission.None,
                        DeniedPermissions: RealmPermission.ViewChannel)
                ]);

            var service = CreateService(database.Context);

            ResponseStatus result = await service.CheckChannelPermissionAsync(
                scenario.Member.Id,
                scenario.Channel.Id,
                scenario.Realm.Id,
                RealmPermission.ViewChannel);

            Assert.That(result, Is.EqualTo(ResponseStatus.Forbidden));
        }

        private static PermissionService CreateService(AetherDbContext context)
        {
            return new PermissionService(
                new RealmRepository(context),
                new ChannelRepository(context));
        }

        private static async Task<TestScenario> CreateScenarioAsync(
            AetherDbContext context,
            bool ownerIsMember = false,
            bool includeMembership = true,
            bool membershipIsDeleted = false,
            bool memberIsDeleted = false,
            RolePermissionSetup[]? roleSetups = null)
        {
            ApplicationUser owner = CreateUser("owner");
            ApplicationUser member = ownerIsMember
                ? owner
                : CreateUser("member");

            member.IsDeleted = memberIsDeleted;

            var realm = new Realm
            {
                Id = Guid.NewGuid(),
                Name = "Test realm",
                CreatedAt = DateTime.UtcNow,
                OwnerId = owner.Id,
                Owner = owner,
                InviteCode = Guid.NewGuid().ToString("N"),
                IsPublic = false
            };

            var membership = new RealmUser
            {
                RealmId = realm.Id,
                Realm = realm,
                UserId = member.Id,
                User = member,
                JoinedAt = DateTime.UtcNow,
                IsDeleted = membershipIsDeleted
            };

            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = "General",
                RealmId = realm.Id,
                Realm = realm,
                Position = 0
            };

            var channel = new TextChannel
            {
                Id = Guid.NewGuid(),
                Name = "general",
                RealmId = realm.Id,
                CategoryId = category.Id,
                Category = category,
                Position = 0
            };

            category.Channels.Add(channel);
            realm.Categories.Add(category);

            if (includeMembership)
            {
                realm.Members.Add(membership);

                foreach (RolePermissionSetup setup in roleSetups ?? [])
                {
                    var role = new Role
                    {
                        Id = Guid.NewGuid(),
                        Name = $"Test role {Guid.NewGuid():N}",
                        Description = "Permission test role",
                        HexColor = "#ffffff",
                        Permissions = setup.Permissions,
                        RealmId = realm.Id,
                        Realm = realm
                    };

                    realm.Roles.Add(role);

                    var assignment = new RealmUserRole
                    {
                        RealmId = realm.Id,
                        UserId = member.Id,
                        RoleId = role.Id,
                        Membership = membership,
                        Role = role
                    };

                    membership.Roles.Add(assignment);
                    role.RealmUsers.Add(assignment);

                    if (setup.AllowedPermissions != RealmPermission.None ||
                        setup.DeniedPermissions != RealmPermission.None)
                    {
                        var permissionOverride = new ChannelPermission
                        {
                            RealmId = realm.Id,
                            ChannelId = channel.Id,
                            Channel = channel,
                            RoleId = role.Id,
                            Role = role,
                            AllowedPermissions = setup.AllowedPermissions,
                            DeniedPermissions = setup.DeniedPermissions
                        };

                        channel.PermissionOverrides.Add(permissionOverride);
                        role.ChannelPermissions.Add(permissionOverride);
                    }
                }
            }

            context.Realms.Add(realm);
            await context.SaveChangesAsync();

            return new TestScenario(realm, owner, member, membership, category, channel);
        }

        private static ApplicationUser CreateUser(string prefix)
        {
            string uniqueId = Guid.NewGuid().ToString("N");

            return new ApplicationUser
            {
                Id = uniqueId,
                UserName = $"{prefix}-{uniqueId}",
                NormalizedUserName = $"{prefix}-{uniqueId}".ToUpperInvariant()
            };
        }

        private sealed record RolePermissionSetup(
            RealmPermission Permissions,
            RealmPermission AllowedPermissions = RealmPermission.None,
            RealmPermission DeniedPermissions = RealmPermission.None);

        private sealed record TestScenario(
            Realm Realm,
            ApplicationUser Owner,
            ApplicationUser Member,
            RealmUser Membership,
            Category Category,
            TextChannel Channel);

        private sealed class TestDatabase : IAsyncDisposable
        {
            private readonly SqliteConnection _connection;

            private TestDatabase(SqliteConnection connection, AetherDbContext context)
            {
                _connection = connection;
                Context = context;
            }

            public AetherDbContext Context { get; }

            public static async Task<TestDatabase> CreateAsync()
            {
                var connection = new SqliteConnection("Data Source=:memory:");
                await connection.OpenAsync();

                var options = new DbContextOptionsBuilder<AetherDbContext>()
                    .UseSqlite(connection)
                    .Options;

                var context = new AetherDbContext(options);
                await context.Database.EnsureCreatedAsync();

                return new TestDatabase(connection, context);
            }

            public async ValueTask DisposeAsync()
            {
                await Context.DisposeAsync();
                await _connection.DisposeAsync();
            }
        }
    }
}

