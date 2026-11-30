using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Tags.GetTagById;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Tags
{
    public class GetTagByIdHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnTag_WhenTagExists()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();

            var tag = new Tag("C#");

            tagRepository
                .GetByIdAsync(tag.Id, Arg.Any<CancellationToken>())
                .Returns(tag);

            var handler = new GetTagByIdHandler(tagRepository);

            // Act
            var result = await handler.HandleAsync(tag.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(tag.Id, result.Id);
            Assert.Equal(tag.Name, result.Name);
            Assert.Equal(tag.Slug, result.Slug);

            await tagRepository
                .Received(1)
                .GetByIdAsync(tag.Id, Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenTagDoesNotExist()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var tagId = Guid.NewGuid();

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns((Tag?)null);

            var handler = new GetTagByIdHandler(tagRepository);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(tagId));

            // Assert
            Assert.Equal("Tag was not found.", exception.Message);

            await tagRepository
                .Received(1)
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>());
        }


    }
}
