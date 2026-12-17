using Aether.Data;
using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Core.Data.Category;
using Services.Core.Data.Category.Request;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class CategoryServiceIntegrationTests
    {
        [Test]
        public async Task CreateCategoryAsync_WhenNameIsBlank_ReturnsInvalidRequest()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Success);

            var service = CreateService(database.Context, permissions);

            var request = new CreateCategoryRequest
            {
                RealmId = Guid.NewGuid(),
                CategoryName = "   " // 3 spaces
            };

            // Act
            var response = await service.CreateCategoryAsync(request, "user-1");

            // Assert
            Assert.That(response.Status, Is.EqualTo(ResponseStatus.InvalidRequest));

            Assert.That(permissions.CallCount, Is.Zero);
        }

        [Test]
        public async Task CreateCategoryAsync_WhenPermissionIsDenied_ReturnsForbidden()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Forbidden);

            var service = CreateService(database.Context, permissions);

            var request = CreateRequest(Guid.NewGuid(), "announcements");

            // Act
            var response = await service.CreateCategoryAsync(request, "user-1");

            // Assert
            Assert.That(response.Status, Is.EqualTo(ResponseStatus.Forbidden));

            Assert.That(permissions.LastPermission, Is.EqualTo(RealmPermission.ManageCategories));

            Assert.That(await database.Context.Set<Category>().ToListAsync(), Is.Empty);
        }

        [Test]
        public async Task CreateCategoryAsync_WhenAuthorized_TrimsNameAndUsesNextPosition()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            Realm realm = await AddRealmAsync(database.Context);

            database.Context.Set<Category>().Add(new Category
            {
                Id = Guid.NewGuid(),
                Name = "existing",
                RealmId = realm.Id,
                Position = 4
            });

            await database.Context.SaveChangesAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Success);

            var service = CreateService(database.Context, permissions);

            var request = CreateRequest(realm.Id, "  New category  ");

            // Act
            var response = await service.CreateCategoryAsync(request, realm.OwnerId);

            // Assert
            Assert.That(response.Status, Is.EqualTo(ResponseStatus.Success));

            Assert.That(response.CategoryId.HasValue, Is.True);

            Assert.That(permissions.LastPermission, Is.EqualTo(RealmPermission.ManageCategories));

            Assert.That(permissions.LastRealmId, Is.EqualTo(realm.Id));

            Assert.That(permissions.LastUserId, Is.EqualTo(realm.OwnerId));


            Guid createdCategoryId = response.CategoryId.GetValueOrDefault();
            Category createdCategory = await database.Context.Set<Category>()
                .AsNoTracking()
                .SingleAsync(category => category.Id == createdCategoryId);

            Assert.That(createdCategory.Name, Is.EqualTo("New category"));
            Assert.That(createdCategory.Position, Is.EqualTo(5));
            Assert.That(createdCategory.RealmId, Is.EqualTo(realm.Id));
        }

        [Test]
        public async Task CreateCategoryAsync_WhenRealmDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            var permissions = new PermissionServiceStub(ResponseStatus.Success);
            var service = CreateService(database.Context, permissions);
            var request = CreateRequest(Guid.NewGuid(), "announcements");

            // Act
            var response = await service.CreateCategoryAsync(request, "user-1");

            // Assert
            Assert.That(response.Status, Is.EqualTo(ResponseStatus.NotFound));
        }

        [Test]
        public async Task DeleteCategoryAsync_WhenIdsAreInvalid_ReturnsInvalidRequest()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Success);

            var service = CreateService(database.Context, permissions);

            var request = new DeleteCategoryRequest
            {
                RealmId = Guid.Empty,
                CategoryId = Guid.NewGuid()
            };

            // Act
            ResponseStatus response = await service.DeleteCategoryAsync(request, "user-1");

            // Assert
            Assert.That(response, Is.EqualTo(ResponseStatus.InvalidRequest));

            Assert.That(permissions.CallCount, Is.Zero);
        }

        [Test]
        public async Task DeleteCategoryAsync_WhenPermissionIsDenied_ReturnsForbidden()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Forbidden);

            var service = CreateService(database.Context, permissions);

            var request = new DeleteCategoryRequest
            {
                RealmId = Guid.NewGuid(),
                CategoryId = Guid.NewGuid()
            };

            // Act
            ResponseStatus response = await service.DeleteCategoryAsync(request, "user-1");

            // Assert
            Assert.That(response, Is.EqualTo(ResponseStatus.Forbidden));
        }

        [Test]
        public async Task DeleteCategoryAsync_WhenCategoryBelongsToAnotherRealm_ReturnsNotFound()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            Realm requestedRealm = await AddRealmAsync(database.Context);

            Realm categoryRealm = await AddRealmAsync(database.Context);

            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = "private",
                RealmId = categoryRealm.Id,
                Position = 0
            };

            database.Context.Set<Category>().Add(category);

            await database.Context.SaveChangesAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Success);

            var service = CreateService(database.Context, permissions);

            var request = new DeleteCategoryRequest
            {
                RealmId = requestedRealm.Id,
                CategoryId = category.Id
            };

            // Act
            ResponseStatus response = await service.DeleteCategoryAsync(request, requestedRealm.OwnerId);

            // Assert
            Assert.That(response, Is.EqualTo(ResponseStatus.NotFound));
            Assert.That(await database.Context.Set<Category>().AnyAsync(item => item.Id == category.Id), Is.True);
        }

        [Test]
        public async Task DeleteCategoryAsync_WhenCategoryExists_DeletesItAndReturnsSuccess()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            Realm realm = await AddRealmAsync(database.Context);
            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = "general",
                RealmId = realm.Id,
                Position = 0
            };
            database.Context.Set<Category>().Add(category);
            await database.Context.SaveChangesAsync();

            var permissions = new PermissionServiceStub(ResponseStatus.Success);
            var service = CreateService(database.Context, permissions);
            var request = new DeleteCategoryRequest
            {
                RealmId = realm.Id,
                CategoryId = category.Id
            };

            // Act
            ResponseStatus response = await service.DeleteCategoryAsync(request, realm.OwnerId);

            // Assert
            Assert.That(response, Is.EqualTo(ResponseStatus.Success));
            Assert.That(await database.Context.Set<Category>().AnyAsync(item => item.Id == category.Id), Is.False);
        }

        private static CategoryService CreateService(
            AetherDbContext context,
            IPermissionService permissions)
        {
            return new CategoryService(
                new RealmRepository(context),
                new CategoryRepository(context),
                permissions,
                NullLogger<CategoryService>.Instance);
        }

        private static CreateCategoryRequest CreateRequest(Guid realmId, string name)
        {
            return new CreateCategoryRequest
            {
                RealmId = realmId,
                CategoryName = name
            };
        }

        private static async Task<Realm> AddRealmAsync(AetherDbContext context)
        {
            string uniqueId = Guid.NewGuid().ToString("N");
            var owner = new ApplicationUser
            {
                Id = uniqueId,
                UserName = $"owner-{uniqueId}",
                NormalizedUserName = $"OWNER-{uniqueId}"
            };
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

            context.Users.Add(owner);
            context.Realms.Add(realm);
            await context.SaveChangesAsync();

            return realm;
        }

        private sealed class PermissionServiceStub(ResponseStatus responseStatus) : IPermissionService
        {
            public int CallCount { get; private set; }
            public Guid LastRealmId { get; private set; }
            public string? LastUserId { get; private set; }
            public RealmPermission LastPermission { get; private set; }

            public Task<ResponseStatus> CheckRealmPermissionAsync(
                string userId,
                Guid realmId,
                RealmPermission permission)
            {
                CallCount++;

                LastUserId = userId;

                LastRealmId = realmId;

                LastPermission = permission;

                return Task.FromResult(responseStatus);
            }

            public Task<ResponseStatus> CheckChannelPermissionAsync(
                string userId,
                Guid channelId,
                Guid realmId,
                RealmPermission permission)
            {
                return Task.FromResult(responseStatus);
            }

            public Task<ResponseStatus> CheckChannelPermissionPerRoleAsync(
                string userId,
                Guid channelId,
                Guid realmId,
                RealmPermission permission)
            {
                return Task.FromResult(responseStatus);
            }

            public Task<ResponseStatus> CheckChannelPermissionAggregateAsync(
                string userId,
                Guid channelId,
                Guid realmId,
                RealmPermission permission)
            {
                return Task.FromResult(responseStatus);
            }

            public Task<IReadOnlyCollection<Guid>> GetPermittedChannelIdsAsync(string userId, Guid realmId, RealmPermission permission)
            {
                return Task.FromResult<IReadOnlyCollection<Guid>>(Array.Empty<Guid>());
            }
        }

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
                    .UseSqlite(connection).Options;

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
