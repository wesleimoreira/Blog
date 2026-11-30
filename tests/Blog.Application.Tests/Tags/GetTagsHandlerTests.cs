using Blog.Application.Abstractions.Repositories;
using Blog.Application.Features.Tags.GetTags;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Tags
{
    public class GetTagsHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnTags_WhenTagsExist()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();

            var tags = new List<Tag>
            {
                new("C#"),
                new("ASP.NET")
            };

            tagRepository
                .GetAllAsync(Arg.Any<CancellationToken>())
                .Returns(tags);

            var handler = new GetTagsHandler(tagRepository);

            // Act
            var result = await handler.HandleAsync();

            // Assert
            Assert.Equal(2, result.Count);

            Assert.Equal(tags[0].Id, result[0].Id);
            Assert.Equal(tags[0].Name, result[0].Name);
            Assert.Equal(tags[0].Slug, result[0].Slug);

            Assert.Equal(tags[1].Id, result[1].Id);
            Assert.Equal(tags[1].Name, result[1].Name);
            Assert.Equal(tags[1].Slug, result[1].Slug);

            await tagRepository
                .Received(1)
                .GetAllAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldReturnEmptyList_WhenNoTagsExist()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();

            tagRepository
                .GetAllAsync(Arg.Any<CancellationToken>())
                .Returns([]);

            var handler = new GetTagsHandler(tagRepository);

            // Act
            var result = await handler.HandleAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);

            await tagRepository
                .Received(1)
                .GetAllAsync(Arg.Any<CancellationToken>());
        }



    }
}
