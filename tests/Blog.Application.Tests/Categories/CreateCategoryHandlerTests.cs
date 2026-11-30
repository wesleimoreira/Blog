using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Categories.CreateCategory;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class CreateCategoryHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldCreateCategory_WhenRequestIsValid()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCategoryValidator();

            categoryRepository
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new CreateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new CreateCategoryRequest(
                "Technology",
                "Technology articles");

            // Act
            var result = await handler.HandleAsync(request);

            // Assert
            Assert.NotEqual(Guid.Empty, result);

            await categoryRepository.Received(1)
                .AddAsync(
                    Arg.Is<Category>(category =>
                        category.Name == "Technology" &&
                        category.Slug == "technology"),
                    Arg.Any<CancellationToken>());

            await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenSlugAlreadyExists()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCategoryValidator();

            categoryRepository
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new CreateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new CreateCategoryRequest(
                "Technology",
                "Technology articles");

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(() => handler.HandleAsync(request));

            // Assert
            Assert.Equal(
                "A category with this name already exists.",
                exception.Message);

            await categoryRepository.DidNotReceive()
                .AddAsync(
                    Arg.Any<Category>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRequestIsInvalid()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCategoryValidator();

            var handler = new CreateCategoryHandler(
                categoryRepository,
                unitOfWork,
                validator);

            var request = new CreateCategoryRequest(
                string.Empty,
                "Technology articles");

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => handler.HandleAsync(request));

            // Assert
            Assert.Contains("Name", exception.Errors.Keys);

            await categoryRepository.DidNotReceive()
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>());

            await categoryRepository.DidNotReceive()
                .AddAsync(
                    Arg.Any<Category>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }
    }
}
