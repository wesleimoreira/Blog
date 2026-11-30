using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Comments.DeleteComment;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Comments
{
    public class DeleteCommentHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldDeleteComment_WhenUserIsOwner()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var userId = Guid.NewGuid();

            var comment = new Comment(
                "Comment content",
                Guid.NewGuid(),
                userId);

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new DeleteCommentHandler(
                commentRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(
                comment.Id,
                userId,
                false);

            // Assert
            commentRepository.Received(1).Remove(comment);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldDeleteComment_WhenUserIsAdmin()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var ownerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();

            var comment = new Comment(
                "Comment content",
                Guid.NewGuid(),
                ownerId);

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new DeleteCommentHandler(
                commentRepository,
                unitOfWork);

            // Act
            await handler.HandleAsync(
                comment.Id,
                adminId,
                true);

            // Assert
            commentRepository.Received(1).Remove(comment);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenUserIsNotOwnerOrAdmin()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var ownerId = Guid.NewGuid();
            var currentUserId = Guid.NewGuid();

            var comment = new Comment(
                "Comment content",
                Guid.NewGuid(),
                ownerId);

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new DeleteCommentHandler(
                commentRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    comment.Id,
                    currentUserId,
                    false));

            // Assert
            Assert.Equal("Comment not found.", exception.Message);

            commentRepository.DidNotReceive().Remove(Arg.Any<Comment>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenCommentDoesNotExist()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var commentId = Guid.NewGuid();

            commentRepository
                .GetByIdAsync(commentId, Arg.Any<CancellationToken>())
                .Returns((Comment?)null);

            var handler = new DeleteCommentHandler(
                commentRepository,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    commentId,
                    Guid.NewGuid(),
                    false));

            // Assert
            Assert.Equal("Comment not found.", exception.Message);

            commentRepository.DidNotReceive().Remove(Arg.Any<Comment>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
