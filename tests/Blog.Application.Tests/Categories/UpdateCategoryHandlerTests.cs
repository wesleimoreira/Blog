using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Categories.UpdateCategory;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class UpdateCategoryHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldUpdateCategory_WhenRequestIsValid()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCategoryValidator();

            var category = new Category(
                "Technology",
                "Old description");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            categoryRepository
                .ExistsBySlugAsync(
                    "programming",
                    category.Id,
                    Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new UpdateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new UpdateCategoryRequest(
                "Programming",
                "Programming articles");

            // Act
            await handler.HandleAsync(category.Id, request);

            // Assert
            Assert.Equal("Programming", category.Name);
            Assert.Equal("programming", category.Slug);
            Assert.Equal("Programming articles", category.Description);
            Assert.NotNull(category.UpdatedAt);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenCategoryDoesNotExist()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCategoryValidator();

            var categoryId = Guid.NewGuid();

            categoryRepository
                .GetByIdAsync(categoryId, Arg.Any<CancellationToken>())
                .Returns((Category?)null);

            var handler = new UpdateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new UpdateCategoryRequest(
                "Programming",
                "Programming articles");

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(categoryId, request));

            // Assert
            Assert.Equal("Category was not found.", exception.Message);

            await categoryRepository.DidNotReceive()
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenSlugAlreadyExists()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCategoryValidator();

            var category = new Category(
                "Technology",
                "Technology articles");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            categoryRepository
                .ExistsBySlugAsync(
                    "programming",
                    category.Id,
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new UpdateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new UpdateCategoryRequest(
                "Programming",
                "Programming articles");

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(() => handler.HandleAsync(category.Id, request));

            // Assert
            Assert.Equal(
                "A category with this name already exists.",
                exception.Message);

            Assert.Equal("Technology", category.Name);
            Assert.Equal("technology", category.Slug);

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRequestIsInvalid()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCategoryValidator();

            var categoryId = Guid.NewGuid();

            var handler = new UpdateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new UpdateCategoryRequest(
                string.Empty,
                "Programming articles");

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => handler.HandleAsync(categoryId, request));

            // Assert
            Assert.Contains("Name", exception.Errors.Keys);

            await categoryRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
