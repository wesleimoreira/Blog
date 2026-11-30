using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Tags.DeleteTag;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class DeleteTagHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldDeleteTag_WhenTagHasNoPosts()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var tag = new Tag("Dot Net");
            var tagId = tag.Id;

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns(tag);

            tagRepository
                .HasPostsAsync(tagId, Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new DeleteTagHandler(
                tagRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(tagId);

            // Assert
            tagRepository.Received(1).Remove(tag);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenTagHasPosts()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var tag = new Tag("Dot Net");
            var tagId = tag.Id;

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns(tag);

            tagRepository
                .HasPostsAsync(tagId, Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new DeleteTagHandler(
                tagRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(tagId));

            // Assert
            Assert.Equal(
                "Tag cannot be deleted because it is associated with posts.",
                exception.Message);

            tagRepository.DidNotReceive().Remove(Arg.Any<Tag>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenTagDoesNotExist()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var tagId = Guid.NewGuid();

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns((Tag?)null);

            var handler = new DeleteTagHandler(
                tagRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(tagId));

            // Assert
            Assert.Equal("Tag was not found.", exception.Message);

            await tagRepository.DidNotReceive()
                .HasPostsAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            tagRepository.DidNotReceive().Remove(Arg.Any<Tag>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }
    }
}
