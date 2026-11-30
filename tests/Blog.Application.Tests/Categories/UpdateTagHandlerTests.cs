using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Tags.UpdateTag;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class UpdateTagHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldUpdateTag_WhenRequestIsValid()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateTagValidator();

            var tag = new Tag("Dot Net");

            var tagId = tag.Id;

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns(tag);

            tagRepository
                .ExistsBySlugAsync(
                    "csharp",
                    tagId,
                    Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new UpdateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdateTagRequest("CSharp");

            // Act
            await handler.HandleAsync(tagId, request);

            // Assert
            Assert.Equal("CSharp", tag.Name);
            Assert.Equal("csharp", tag.Slug);
            Assert.NotNull(tag.UpdatedAt);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenTagDoesNotExist()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateTagValidator();

            var tagId = Guid.NewGuid();

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns((Tag?)null);

            var handler = new UpdateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdateTagRequest("CSharp");

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(tagId, request));

            // Assert
            Assert.Equal("Tag was not found.", exception.Message);

            await tagRepository.DidNotReceive()
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenSlugAlreadyExists()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateTagValidator();

            var tag = new Tag("Dot Net");
            var tagId = tag.Id;

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns(tag);

            tagRepository
                .ExistsBySlugAsync(
                    "csharp",
                    tagId,
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new UpdateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdateTagRequest("CSharp");

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(tagId, request));

            // Assert
            Assert.Equal("A tag with this name already exists.", exception.Message);

            Assert.Equal("Dot Net", tag.Name);
            Assert.Equal("dot-net", tag.Slug);

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRequestIsInvalid()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new UpdateTagValidator();

            var handler = new UpdateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var tagId = Guid.NewGuid();
            var request = new UpdateTagRequest(string.Empty);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(tagId, request));

            // Assert
            Assert.Contains("Name", exception.Errors.Keys);

            await tagRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await tagRepository.DidNotReceive()
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
