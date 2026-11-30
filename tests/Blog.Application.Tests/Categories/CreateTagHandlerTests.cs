using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Tags.CreateTag;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Categories
{
    public class CreateTagHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldCreateTag_WhenRequestIsValid()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateTagValidator();

            tagRepository
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new CreateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreateTagRequest("Dot Net");

            // Act
            var result = await handler.HandleAsync(request);

            // Assert
            Assert.NotEqual(Guid.Empty, result);

            await tagRepository.Received(1)
                .AddAsync(
                    Arg.Is<Tag>(tag =>
                        tag.Name == "Dot Net" &&
                        tag.Slug == "dot-net"),
                    Arg.Any<CancellationToken>());

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenTagAlreadyExists()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateTagValidator();

            tagRepository
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new CreateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreateTagRequest("Dot Net");

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Equal("A tag with this name already exists.", exception.Message);

            await tagRepository.DidNotReceive()
                .AddAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRequestIsInvalid()
        {
            // Arrange
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();
            var validator = new CreateTagValidator();

            var handler = new CreateTagHandler(
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreateTagRequest(string.Empty);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Contains("Name", exception.Errors.Keys);

            await tagRepository.DidNotReceive()
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>());

            await tagRepository.DidNotReceive()
                .AddAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
