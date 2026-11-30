using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Comments.UpdateComment;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Comments
{
    public class UpdateCommentHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldUpdateComment_WhenUserIsOwner()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCommentValidator();

            var userId = Guid.NewGuid();

            var comment = new Comment(
                "Original comment",
                Guid.NewGuid(),
                userId);

            var request = new UpdateCommentRequest(
                "Updated comment");

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new UpdateCommentHandler(
                commentRepository,
                unitOfWork,
                validator);

            // Act
            await handler.HandleAsync(
                comment.Id,
                request,
                userId,
                false);

            // Assert
            Assert.Equal("Updated comment", comment.Content);

            Assert.NotNull(comment.UpdatedAt);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldUpdateComment_WhenUserIsAdmin()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCommentValidator();

            var ownerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();

            var comment = new Comment(
                "Original comment",
                Guid.NewGuid(),
                ownerId);

            var request = new UpdateCommentRequest(
                "Updated by admin");

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new UpdateCommentHandler(
                commentRepository,
                unitOfWork,
                validator);

            // Act
            await handler.HandleAsync(
                comment.Id,
                request,
                adminId,
                true);

            // Assert
            Assert.Equal("Updated by admin", comment.Content);
            Assert.NotNull(comment.UpdatedAt);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenUserIsNotOwnerOrAdmin()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCommentValidator();

            var ownerId = Guid.NewGuid();
            var currentUserId = Guid.NewGuid();

            var comment = new Comment(
                "Original comment",
                Guid.NewGuid(),
                ownerId);

            var request = new UpdateCommentRequest(
                "Unauthorized update");

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new UpdateCommentHandler(
                commentRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    comment.Id,
                    request,
                    currentUserId,
                    false));

            // Assert
            Assert.Equal("Comment not found.", exception.Message);
            Assert.Equal("Original comment", comment.Content);

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenCommentDoesNotExist()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCommentValidator();

            var commentId = Guid.NewGuid();

            var request = new UpdateCommentRequest(
                "Updated comment");

            commentRepository
                .GetByIdAsync(commentId, Arg.Any<CancellationToken>())
                .Returns((Comment?)null);

            var handler = new UpdateCommentHandler(
                commentRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    commentId,
                    request,
                    Guid.NewGuid(),
                    false));

            // Assert
            Assert.Equal("Comment not found.", exception.Message);

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenContentIsEmpty()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCommentValidator();

            var request = new UpdateCommentRequest(string.Empty);

            var handler = new UpdateCommentHandler(
                commentRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
                () => handler.HandleAsync(
                    Guid.NewGuid(),
                    request,
                    Guid.NewGuid(),
                    false));

            // Assert
            Assert.Contains(exception.Errors, error => error.PropertyName == "Content");

            await commentRepository.DidNotReceive()
                .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenContentExceedsMaximumLength()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateCommentValidator();

            var request = new UpdateCommentRequest(
                new string('A', 1001));

            var handler = new UpdateCommentHandler(
                commentRepository,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
                () => handler.HandleAsync(
                    Guid.NewGuid(),
                    request,
                    Guid.NewGuid(),
                    false));

            // Assert
            Assert.Contains(exception.Errors, error => error.PropertyName == "Content");

            await commentRepository.DidNotReceive()
                .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
