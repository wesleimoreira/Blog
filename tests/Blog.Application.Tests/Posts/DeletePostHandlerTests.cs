using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Posts.DeletePost;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Posts
{
    public class DeletePostHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldDeletePost_WhenUserIsAuthor()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var authorId = Guid.NewGuid();

            var post = new Post(
                "Post Title",
                "Post Summary",
                "Post Content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new DeletePostHandler(
                postRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(post.Id, authorId, false);

            // Assert
            postRepository.Received(1).Remove(post);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldDeletePost_WhenUserIsAdmin()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var authorId = Guid.NewGuid();
            var adminId = Guid.NewGuid();

            var post = new Post(
                "Post Title",
                "Post Summary",
                "Post Content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new DeletePostHandler(
                postRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(post.Id, adminId, true);

            // Assert
            postRepository.Received(1).Remove(post);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenUserIsNotAuthorOrAdmin()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var authorId = Guid.NewGuid();
            var currentUserId = Guid.NewGuid();

            var post = new Post(
                "Post Title",
                "Post Summary",
                "Post Content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new DeletePostHandler(
                postRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(post.Id, currentUserId, false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            postRepository.DidNotReceive().Remove(Arg.Any<Post>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostDoesNotExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var postId = Guid.NewGuid();
            var currentUserId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(postId, Arg.Any<CancellationToken>())
                .Returns((Post?)null);

            var handler = new DeletePostHandler(
                postRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(postId, currentUserId, false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            postRepository.DidNotReceive().Remove(Arg.Any<Post>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
