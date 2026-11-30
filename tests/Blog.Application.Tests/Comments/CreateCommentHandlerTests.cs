using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Comments.CreateComment;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Comments
{
    public class CreateCommentHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldCreateComment_WhenRequestIsValidAndPostIsPublished()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCommentValidator();

            var userId = Guid.NewGuid();
            var categoryId = Guid.NewGuid();

            var post = new Post(
                "Post Title",
                "Post Summary",
                "Post Content",
                Guid.NewGuid(),
                categoryId);

            post.Publish();

            var request = new CreateCommentRequest(
                "This is a valid comment.",
                post.Id);

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new CreateCommentHandler(
                commentRepository,
                postRepository,
                unitOfWork,
                validator);

            // Act
            var result = await handler.HandleAsync(request, userId);

            // Assert
            Assert.NotEqual(Guid.Empty, result);

            await commentRepository.Received(1)
                .AddAsync(
                    Arg.Is<Comment>(comment =>
                        comment.Id == result &&
                        comment.Content == request.Content &&
                        comment.PostId == post.Id &&
                        comment.UserId == userId &&
                        !comment.IsApproved),
                    Arg.Any<CancellationToken>());

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostDoesNotExist()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCommentValidator();

            var postId = Guid.NewGuid();

            var request = new CreateCommentRequest(
                "This is a valid comment.",
                postId);

            postRepository
                .GetByIdAsync(postId, Arg.Any<CancellationToken>())
                .Returns((Post?)null);

            var handler = new CreateCommentHandler(
                commentRepository,
                postRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Equal("Post not found.", exception.Message);

            await commentRepository.DidNotReceive()
                .AddAsync(Arg.Any<Comment>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostIsNotPublished()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCommentValidator();

            var post = new Post(
                "Post Title",
                "Post Summary",
                "Post Content",
                Guid.NewGuid(),
                Guid.NewGuid());

            var request = new CreateCommentRequest(
                "This is a valid comment.",
                post.Id);

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new CreateCommentHandler(
                commentRepository,
                postRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Equal("Post not found.", exception.Message);

            await commentRepository.DidNotReceive()
                .AddAsync(Arg.Any<Comment>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenContentIsEmpty()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCommentValidator();

            var request = new CreateCommentRequest(
                string.Empty,
                Guid.NewGuid());

            var handler = new CreateCommentHandler(
                commentRepository,
                postRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Contains(exception.Errors, error => error.PropertyName == "Content");

            await postRepository.DidNotReceive()
                .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

            await commentRepository.DidNotReceive()
                .AddAsync(Arg.Any<Comment>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenPostIdIsEmpty()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var postRepository = Substitute.For<IPostRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateCommentValidator();

            var request = new CreateCommentRequest(
                "This is a valid comment.",
                Guid.Empty);

            var handler = new CreateCommentHandler(
                commentRepository,
                postRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Contains(exception.Errors, error => error.PropertyName == "PostId");

            await postRepository.DidNotReceive()
                .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

            await commentRepository.DidNotReceive()
                .AddAsync(Arg.Any<Comment>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
