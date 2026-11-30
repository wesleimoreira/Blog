using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Posts.PublishPost;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Posts
{
    public class PublishPostHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldPublishPost_WhenAuthorRequestsOwnPost()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var authorId = Guid.NewGuid();
            var categoryId = Guid.NewGuid();

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                authorId,
                categoryId);

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new PublishPostHandler(
                postRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(post.Id, authorId, false);

            // Assert
            Assert.True(post.IsPublished);
            Assert.NotNull(post.PublishedAt);

            await postRepository
                .Received(1)
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>());

            await unitOfWork
                .Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldPublishPost_WhenAdminRequestsPostFromAnotherAuthor()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var authorId = Guid.NewGuid();
            var adminId = Guid.NewGuid();

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new PublishPostHandler(postRepository, unitOfWork);

            // Act
            await handler.HandleAsync(post.Id, adminId, true);

            // Assert
            Assert.True(post.IsPublished);
            Assert.NotNull(post.PublishedAt);

            await unitOfWork
                .Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenUserIsNotAuthorOrAdmin()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var authorId = Guid.NewGuid();
            var anotherUserId = Guid.NewGuid();

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new PublishPostHandler(postRepository, unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(post.Id, anotherUserId, false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);
            Assert.False(post.IsPublished);

            await unitOfWork
                .DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostDoesNotExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var postId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(postId, Arg.Any<CancellationToken>())
                .Returns((Post?)null);

            var handler = new PublishPostHandler(postRepository, unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(postId, Guid.NewGuid(), false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            await unitOfWork
                .DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

    }
}
