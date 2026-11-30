using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Posts.UpdatePost;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Posts
{
    public class UpdatePostHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldUpdatePost_WhenRequestIsValid()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new UpdatePostValidator();

            var authorId = Guid.NewGuid();

            var post = new Post(
                "Old Title",
                "Old Summary",
                "Old Content",
                authorId,
                Guid.NewGuid());

            var category = new Category("Technology", "Technology category");

            var tag1 = new Tag("Dot Net");
            var tag2 = new Tag("CSharp");

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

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
                    "clean-architecture-with-net",
                    post.Id,
                    Arg.Any<CancellationToken>())
                .Returns(false);

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                "Clean Architecture with .NET",
                "Understanding Clean Architecture",
                "Content about Clean Architecture and .NET.",
                category.Id,
                new List<Guid> { tag1.Id, tag2.Id });

            // Act
            await handler.HandleAsync(
                post.Id,
                request,
                authorId,
                false);

            // Assert
            Assert.Equal(request.Title, post.Title);
            Assert.Equal(request.Summary, post.Summary);
            Assert.Equal(request.Content, post.Content);
            Assert.Equal(category.Id, post.CategoryId);
            Assert.Equal(2, post.PostTags.Count);
            Assert.NotNull(post.UpdatedAt);

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenUserIsNotAuthorOrAdmin()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new UpdatePostValidator();

            var authorId = Guid.NewGuid();
            var currentUserId = Guid.NewGuid();

            var post = new Post(
                "Old Title",
                "Old Summary",
                "Old Content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                "New Title",
                "New Summary",
                "New Content",
                Guid.NewGuid(),
                []);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    post.Id,
                    request,
                    currentUserId,
                    false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            await categoryRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostDoesNotExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var categoryRepository = Substitute.For<ICategoryRepository>();
            var tagRepository = Substitute.For<ITagRepository>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new UpdatePostValidator();

            var postId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(postId, Arg.Any<CancellationToken>())
                .Returns((Post?)null);

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                "New Title",
                "New Summary",
                "New Content",
                Guid.NewGuid(),
                []);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    postId,
                    request,
                    Guid.NewGuid(),
                    false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            await categoryRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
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

            var validator = new UpdatePostValidator();

            var authorId = Guid.NewGuid();

            var post = new Post(
                "Old Title",
                "Old Summary",
                "Old Content",
                authorId,
                Guid.NewGuid());

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var categoryId = Guid.NewGuid();

            categoryRepository
                .GetByIdAsync(categoryId, Arg.Any<CancellationToken>())
                .Returns((Category?)null);

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                "New Title",
                "New Summary",
                "New Content",
                categoryId,
                []);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    post.Id,
                    request,
                    authorId,
                    false));

            // Assert
            Assert.Equal("Category was not found.", exception.Message);

            await tagRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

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

            var validator = new UpdatePostValidator();

            var authorId = Guid.NewGuid();

            var post = new Post(
                "Old Title",
                "Old Summary",
                "Old Content",
                authorId,
                Guid.NewGuid());

            var category = new Category("Technology", "Technology category");
            var tagId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            tagRepository
                .GetByIdAsync(tagId, Arg.Any<CancellationToken>())
                .Returns((Tag?)null);

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                "New Title",
                "New Summary",
                "New Content",
                category.Id,
                [tagId]);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(
                    post.Id,
                    request,
                    authorId,
                    false));

            // Assert
            Assert.Equal($"Tag {tagId} was not found.", exception.Message);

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

            var validator = new UpdatePostValidator();

            var authorId = Guid.NewGuid();

            var post = new Post(
                "Old Title",
                "Old Summary",
                "Old Content",
                authorId,
                Guid.NewGuid());

            var category = new Category("Technology", "Technology category");

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            categoryRepository
                .GetByIdAsync(category.Id, Arg.Any<CancellationToken>())
                .Returns(category);

            postRepository
                .ExistsBySlugAsync(
                    "new-title",
                    post.Id,
                    Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                "New Title",
                "New Summary",
                "New Content",
                category.Id,
                []);

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(
                    post.Id,
                    request,
                    authorId,
                    false));

            // Assert
            Assert.Equal("A post with this title already exists.", exception.Message);

            Assert.Equal("Old Title", post.Title);
            Assert.Equal("old-title", post.Slug);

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

            var validator = new UpdatePostValidator();

            var handler = new UpdatePostHandler(
                postRepository,
                categoryRepository,
                tagRepository,
                unitOfWork,
                validator);

            var request = new UpdatePostRequest(
                string.Empty,
                "Summary",
                "Content",
                Guid.NewGuid(),
                []);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(
                    Guid.NewGuid(),
                    request,
                    Guid.NewGuid(),
                    false));

            // Assert
            Assert.Contains("Title", exception.Errors.Keys);

            await postRepository.DidNotReceive()
                .GetByIdAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }
    }
}
