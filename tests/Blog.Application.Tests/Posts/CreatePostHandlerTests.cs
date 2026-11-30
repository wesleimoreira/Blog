using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Posts.CreatePost;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Posts
{
    public class CreatePostHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldCreatePost_WhenRequestIsValid()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new CreatePostValidator();

            var category = new Category("Technology", "Technology category");

            var tag1 = new Tag("Dot Net");
            var tag2 = new Tag("CSharp");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            tagRepository
                .GetByIdAsync(tag1.Id, Arg.Any<CancellationToken>())
                .Returns(tag1);

            tagRepository
                .GetByIdAsync(tag2.Id, Arg.Any<CancellationToken>())
                .Returns(tag2);

            postRepository
                 .ExistsBySlugAsync(
                     Arg.Any<string>(),
                     Arg.Any<Guid?>(),
                     Arg.Any<CancellationToken>())
                 .Returns(false);

            var handler = new CreatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var authorId = Guid.NewGuid();

            var request = new CreatePostRequest(
                "Clean Architecture with .NET",
                "Understanding Clean Architecture",
                "Content about Clean Architecture and .NET.",
                category.Id,
                [tag1.Id, tag2.Id]);

            // Act
            var result = await handler.HandleAsync(request, authorId);

            // Assert
            Assert.NotEqual(Guid.Empty, result);

            await postRepository.Received(1)
                .AddAsync(
                    Arg.Is<Post>(post =>
                        post.Title == request.Title &&
                        post.Summary == request.Summary &&
                        post.Content == request.Content &&
                        post.AuthorId == authorId &&
                        post.CategoryId == category.Id &&
                        post.PostTags.Count == 2),
                    Arg.Any<CancellationToken>());

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenCategoryDoesNotExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new CreatePostValidator();

            var categoryId = Guid.NewGuid();

            categoryRepository
                .GetByIdAsync(categoryId, Arg.Any<CancellationToken>())
                .Returns((Category?)null);

            var handler = new CreatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreatePostRequest(
                "Clean Architecture with .NET",
                "Understanding Clean Architecture",
                "Content about Clean Architecture and .NET.",
                categoryId,
                []);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Equal("Category was not found.", exception.Message);

            await tagRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await postRepository.DidNotReceive()
                .AddAsync(Arg.Any<Post>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenTagDoesNotExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new CreatePostValidator();

            var category = new Category("Technology", "Technology category");
            var tagId = Guid.NewGuid();

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns((Tag?)null);

            var handler = new CreatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreatePostRequest(
                "Clean Architecture with .NET",
                "Understanding Clean Architecture",
                "Content about Clean Architecture and .NET.",
                category.Id,
                [tagId]);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Equal($"Tag {tagId} was not found.", exception.Message);

            await postRepository.DidNotReceive()
                .AddAsync(Arg.Any<Post>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenSlugAlreadyExists()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new CreatePostValidator();

            var category = new Category("Technology", "Technology category");

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            postRepository
                .ExistsBySlugAsync(
                    Arg.Any<string>(),
                    Arg.Any<Guid?>(),
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new CreatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreatePostRequest(
                "Clean Architecture with .NET",
                "Understanding Clean Architecture",
                "Content about Clean Architecture and .NET.",
                category.Id,
                []);

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Equal("A post with this title already exists.", exception.Message);

            await postRepository.DidNotReceive()
                .AddAsync(Arg.Any<Post>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRequestIsInvalid()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new CreatePostValidator();

            var handler = new CreatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new CreatePostRequest(
                string.Empty,
                "Summary",
                "Content",
                Guid.NewGuid(),
                []);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(request, Guid.NewGuid()));

            // Assert
            Assert.Contains("Title", exception.Errors.Keys);

            await categoryRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await postRepository.DidNotReceive()
                .AddAsync(Arg.Any<Post>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }
    }
}
