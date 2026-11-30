using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Comments.GetApprovedComments;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Comments
{
    public class GetApprovedCommentsHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostDoesNotExist()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();

            var postId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(postId, Arg.Any<CancellationToken>())
                .Returns((Post?)null);

            var handler = new GetApprovedCommentsHandler(
                commentRepository,
                postRepository);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(postId));

            // Assert
            Assert.Equal("Post not found.", exception.Message);

            await commentRepository
                .DidNotReceive()
                .GetApprovedByPostIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostIsNotPublished()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                Guid.NewGuid(),
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new GetApprovedCommentsHandler(
                commentRepository,
                postRepository);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(post.Id));

            // Assert
            Assert.Equal("Post not found.", exception.Message);

            await commentRepository
                .DidNotReceive()
                .GetApprovedByPostIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldReturnApprovedComments_WhenPostIsPublished()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                Guid.NewGuid(),
                Guid.NewGuid());

            post.Publish();

            var user = new User(
                        "John",
                        "Doe",
                        "john@example.com",
                        "PasswordHash",
                        Guid.NewGuid());

            var comment = new Comment(
                "Great post!",
                post.Id,
                user.Id);

            // Configure the comment's User navigation property
            typeof(Comment)
                .GetProperty(nameof(Comment.User))!
                .SetValue(comment, user);

            commentRepository
                .GetApprovedByPostIdAsync(
                    post.Id,
                    Arg.Any<CancellationToken>())
                .Returns([comment]);

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new GetApprovedCommentsHandler(
                commentRepository,
                postRepository);

            // Act
            var result = await handler.HandleAsync(post.Id);

            // Assert
            var response = Assert.Single(result);

            Assert.Equal(comment.Id, response.Id);
            Assert.Equal("Great post!", response.Content);
            Assert.Equal("John Doe", response.UserName);
            Assert.Equal(comment.CreatedAt, response.CreatedAt);

            await commentRepository
                .Received(1)
                .GetApprovedByPostIdAsync(
                    post.Id,
                    Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldReturnEmptyList_WhenPostHasNoApprovedComments()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                Guid.NewGuid(),
                Guid.NewGuid());

            post.Publish();

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            commentRepository
                .GetApprovedByPostIdAsync(
                    post.Id,
                    Arg.Any<CancellationToken>())
                .Returns(new List<Comment>());

            var handler = new GetApprovedCommentsHandler(
                commentRepository,
                postRepository);

            // Act
            var result = await handler.HandleAsync(post.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);

            await commentRepository
                .Received(1)
                .GetApprovedByPostIdAsync(
                    post.Id,
                    Arg.Any<CancellationToken>());
        }

    }
}
