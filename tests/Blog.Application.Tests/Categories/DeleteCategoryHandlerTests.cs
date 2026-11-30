using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Categories.DeleteCategory;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class DeleteCategoryHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldDeleteCategory_WhenCategoryHasNoPosts()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var category = new Category(
                "Technology",
                "Technology articles");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            categoryRepository
                .HasPostsAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new DeleteCategoryHandler(
                categoryRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(category.Id);

            // Assert
            categoryRepository.Received(1).Remove(category);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenCategoryHasPosts()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var category = new Category(
                "Technology",
                "Technology articles");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            categoryRepository
                .HasPostsAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new DeleteCategoryHandler(
                categoryRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(() => handler.HandleAsync(category.Id));

            // Assert
            Assert.Equal(
                "Category cannot be deleted because it has associated posts.",
                exception.Message);

            categoryRepository.DidNotReceive().Remove(Arg.Any<Category>());

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenCategoryDoesNotExist()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var categoryId = Guid.NewGuid();

            categoryRepository
                .GetByIdAsync(categoryId, Arg.Any<CancellationToken>())
                .Returns((Category?)null);

            var handler = new DeleteCategoryHandler(
                categoryRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(categoryId));

            // Assert
            Assert.Equal("Category was not found.", exception.Message);

            await categoryRepository.DidNotReceive()
                .HasPostsAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            categoryRepository.DidNotReceive().Remove(Arg.Any<Category>());

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
