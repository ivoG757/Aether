using Aether.Data.Models;
using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Core;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Microsoft.Extensions.Logging;
using MockQueryable;
using MockQueryable.EntityFrameworkCore;
using Moq;
using Services.Core.Data.Category;
using Services.Core.Data.Category.Request;

namespace Aether.Services.Core.Tests
{
    [TestFixture]
    public class CategoryServiceUnitTests
    {
        private Mock<IRealmRepository> realmRepositoryMock = null!;
        private Mock<ICategoryRepository> categoryRepositoryMock = null!;
        private Mock<IPermissionService> permissionServiceMock = null!;
        private Mock<ILogger<CategoryService>> loggerMock = null!;
        private CategoryService categoryService = null!;

        [SetUp]
        public void SetUp()
        {
            this.realmRepositoryMock = new Mock<IRealmRepository>(MockBehavior.Strict);

            this.categoryRepositoryMock = new Mock<ICategoryRepository>(MockBehavior.Strict);

            this.permissionServiceMock = new Mock<IPermissionService>(MockBehavior.Strict);

            this.loggerMock = new Mock<ILogger<CategoryService>>();

            this.categoryService = new CategoryService(
                this.realmRepositoryMock.Object,
                this.categoryRepositoryMock.Object,
                this.permissionServiceMock.Object,
                this.loggerMock.Object);
        }

        [Test]
        public async Task CreateCategoryAsync_InvalidRequest_ReturnsInvalidRequestAndDoesNotPersist()
        {
            // Arrange
            var request = new CreateCategoryRequest
            {
                RealmId = Guid.NewGuid(),
                CategoryName = "   "
            };

            // Act
            var result = await this.categoryService.CreateCategoryAsync(request, "user-1");

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidRequest));

            this.permissionServiceMock.Verify(service => 
            service.CheckRealmPermissionAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<RealmPermission>()), Times.Never);

            this.categoryRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Category>()), Times.Never);

            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateCategoryAsync_PermissionDenied_ReturnsForbiddenAndDoesNotPersist()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Forbidden);

            var request = ValidRequest(realmId);

            // Act
            var result = await this.categoryService.CreateCategoryAsync(request, userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));

            this.realmRepositoryMock.Verify(repository => repository.AllAsNoTracking(), Times.Never);

            this.categoryRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Category>()), Times.Never);

            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task CreateCategoryAsync_ValidRequest_CreatesCategoryAtNextPosition()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            const string userId = "user-1";

            var realm = new Realm
            {
                Id = realmId,
                Categories = new List<Category>
                {
                    new Category { Position = 0 },
                    new Category { Position = 4 }
                }
            };

            IQueryable<Realm> realms = new List<Realm> { realm }.BuildMock();

            this.realmRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(realms);

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Success);

            Category? createdCategory = null;

            this.categoryRepositoryMock
                .Setup(repository => repository.AddAsync(It.IsAny<Category>()))
                .Callback<Category>(category => createdCategory = category)
                .Returns(Task.CompletedTask);

            this.categoryRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ReturnsAsync(1);

            var request = ValidRequest(realmId);
            request.CategoryName = "  announcements  ";

            // Act
            var result = await this.categoryService.CreateCategoryAsync(request, userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(createdCategory, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(createdCategory!.Name, Is.EqualTo("announcements")); //Also testing whether the name is trimmed
                Assert.That(createdCategory.Position, Is.EqualTo(5));
                Assert.That(createdCategory.RealmId, Is.EqualTo(realmId));
            });
            this.categoryRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Category>()), Times.Once);
            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task CreateCategoryAsync_RealmDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            const string userId = "user-1";

            IQueryable<Realm> realms = new List<Realm>().BuildMock();

            this.realmRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(realms);

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Success);

            // Act
            var result = await this.categoryService.CreateCategoryAsync(ValidRequest(realmId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));

            this.categoryRepositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Category>()), Times.Never);
        }

        [Test]
        public async Task CreateCategoryAsync_SaveChangesFails_ReturnsGeneralError()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            const string userId = "user-1";

            var realm = new Realm { Id = realmId };

            IQueryable<Realm> realms = new List<Realm> { realm }.BuildMock();

            this.realmRepositoryMock
                .Setup(repository => repository.AllAsNoTracking())
                .Returns(realms);

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Success);

            this.categoryRepositoryMock
                .Setup(repository => repository.AddAsync(It.IsAny<Category>()))
                .Returns(Task.CompletedTask);

            this.categoryRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ThrowsAsync(new InvalidOperationException("save failed"));

            // Act
            var result = await this.categoryService.CreateCategoryAsync(ValidRequest(realmId), userId);

            // Assert
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.GeneralError));
        }

        [Test]
        public async Task DeleteCategoryAsync_InvalidIds_ReturnsInvalidRequestWithoutCheckingPermission()
        {
            // Arrange
            var request = new DeleteCategoryRequest
            {
                RealmId = Guid.Empty,
                CategoryId = Guid.NewGuid()
            };

            // Act
            ResponseStatus result = await this.categoryService.DeleteCategoryAsync(request, "user-1");

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.InvalidRequest));

            this.permissionServiceMock.Verify(
                service => service.CheckRealmPermissionAsync(
                    It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<RealmPermission>()), Times.Never);
        }

        [Test]
        public async Task DeleteCategoryAsync_PermissionDenied_ReturnsForbiddenWithoutQueryingCategory()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            Guid categoryId = Guid.NewGuid();

            const string userId = "user-1";

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Forbidden);

            var request = new DeleteCategoryRequest { RealmId = realmId, CategoryId = categoryId };

            // Act
            ResponseStatus result = await this.categoryService.DeleteCategoryAsync(request, userId);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.Forbidden));

            this.categoryRepositoryMock.Verify(repository => repository.All(), Times.Never);
        }

        [Test]
        public async Task DeleteCategoryAsync_CategoryIsInAnotherRealm_ReturnsNotFoundAndDoesNotDeleteIt()
        {
            // Arrange
            Guid requestedRealmId = Guid.NewGuid();

            Guid otherRealmId = Guid.NewGuid();

            Guid categoryId = Guid.NewGuid();

            const string userId = "user-1";

            var category = new Category { Id = categoryId, RealmId = otherRealmId };

            IQueryable<Category> categories = new List<Category> { category }.BuildMock();

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, requestedRealmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Success);

            this.categoryRepositoryMock
                .Setup(repository => repository.All())
                .Returns(categories);

            var request = new DeleteCategoryRequest
            {
                RealmId = requestedRealmId,
                CategoryId = categoryId
            };

            // Act
            ResponseStatus result = await this.categoryService.DeleteCategoryAsync(request, userId);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.NotFound));
            this.categoryRepositoryMock.Verify(repository => repository.Remove(It.IsAny<Category>()), Times.Never);
            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteCategoryAsync_CategoryExists_RemovesItAndReturnsSuccess()
        {
            // Arrange
            Guid realmId = Guid.NewGuid();

            Guid categoryId = Guid.NewGuid();

            const string userId = "user-1";

            var category = new Category { Id = categoryId, RealmId = realmId };

            IQueryable<Category> categories = new List<Category> { category }.BuildMock();

            this.permissionServiceMock
                .Setup(service => service.CheckRealmPermissionAsync(
                    userId, realmId, RealmPermission.ManageCategories))
                .ReturnsAsync(ResponseStatus.Success);

            this.categoryRepositoryMock
                .Setup(repository => repository.All())
                .Returns(categories);

            this.categoryRepositoryMock
                .Setup(repository => repository.Remove(category));

            this.categoryRepositoryMock
                .Setup(repository => repository.SaveChangesAsync())
                .ReturnsAsync(1);

            var request = new DeleteCategoryRequest { RealmId = realmId, CategoryId = categoryId };

            // Act
            ResponseStatus result = await this.categoryService.DeleteCategoryAsync(request, userId);

            // Assert
            Assert.That(result, Is.EqualTo(ResponseStatus.Success));
            this.categoryRepositoryMock.Verify(repository => repository.Remove(category), Times.Once);
            this.categoryRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        private static CreateCategoryRequest ValidRequest(Guid realmId)
        {
            return new CreateCategoryRequest
            {
                RealmId = realmId,
                CategoryName = "announcements"
            };
        }
    }
}