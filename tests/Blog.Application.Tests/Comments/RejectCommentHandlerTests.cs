using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Comments.RejectComment;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Comments
{
    public class RejectCommentHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldRejectComment_WhenCommentExists()
        {
            // Arrange
            var commentRepository = Substitute.For<ICommentRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var comment = new Comment(
                "This is a test comment",
                Guid.NewGuid(),
                Guid.NewGuid());

            comment.Approve();

            commentRepository
                .GetByIdAsync(comment.Id, Arg.Any<CancellationToken>())
                .Returns(comment);

            var handler = new RejectCommentHandler(commentRepository, unitOfWork);

            // Act
            await handler.HandleAsync(comment.Id);

            // Assert
            Assert.False(comment.IsApproved);

            await unitOfWork
                .Received(1)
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

            var handler = new RejectCommentHandler(commentRepository, unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(commentId));

            // Assert
            Assert.Equal("Comment not found.", exception.Message);

            await unitOfWork
                .DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

    }
}
