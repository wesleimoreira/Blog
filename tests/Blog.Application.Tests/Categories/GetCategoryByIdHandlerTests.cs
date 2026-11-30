using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Categories.GetCategoryById;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class GetCategoryByIdHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnCategory_WhenCategoryExists()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();

            var category = new Category(
                "Technology",
                "Technology description");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            var handler = new GetCategoryByIdHandler(categoryRepository);

            // Act
            var result = await handler.HandleAsync(category.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(category.Id, result.Id);
            Assert.Equal(category.Name, result.Name);
            Assert.Equal(category.Slug, result.Slug);
            Assert.Equal(category.Description, result.Description);

            await categoryRepository
                .Received(1)
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenCategoryDoesNotExist()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();

            var categoryId = Guid.NewGuid();

            categoryRepository
                .GetByIdAsync(categoryId, Arg.Any<CancellationToken>())
                .Returns((Category?)null);

            var handler = new GetCategoryByIdHandler(categoryRepository);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(categoryId));

            // Assert
            Assert.Equal("Category was not found.", exception.Message);

            await categoryRepository
                .Received(1)
                .GetByIdAsync(categoryId, Arg.Any<CancellationToken>());
        }

    }
}
