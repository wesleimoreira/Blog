using Blog.Application.Abstractions.Repositories;
using Blog.Application.Features.Categories.GetCategories;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class GetCategoriesHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnCategories_WhenCategoriesExist()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();

            var categories = new List<Category>
            {
                new("Technology", "Description 1"),
                new("Programming", "Description 2")
            };

            categoryRepository
                .GetAllAsync(Arg.Any<CancellationToken>())
                .Returns(categories);

            var handler = new GetCategoriesHandler(categoryRepository);

            // Act
            var result = await handler.HandleAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            Assert.Equal(categories[0].Id, result[0].Id);
            Assert.Equal(categories[0].Name, result[0].Name);
            Assert.Equal(categories[0].Slug, result[0].Slug);
            Assert.Equal(categories[0].Description, result[0].Description);

            Assert.Equal(categories[1].Id, result[1].Id);
            Assert.Equal(categories[1].Name, result[1].Name);
            Assert.Equal(categories[1].Slug, result[1].Slug);
            Assert.Equal(categories[1].Description, result[1].Description);

            await categoryRepository
                .Received(1)
                .GetAllAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldReturnEmptyList_WhenNoCategoriesExist()
        {
            // Arrange
            var categoryRepository = Substitute.For<ICategoryRepository>();

            categoryRepository
                .GetAllAsync(Arg.Any<CancellationToken>())
                .Returns(new List<Category>());

            var handler = new GetCategoriesHandler(categoryRepository);

            // Act
            var result = await handler.HandleAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);

            await categoryRepository
                .Received(1)
                .GetAllAsync(Arg.Any<CancellationToken>());
        }

    }
}
