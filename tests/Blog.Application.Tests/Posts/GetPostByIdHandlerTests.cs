using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Posts.GetPostById;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Posts
{
    public class GetPostByIdHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnPost_WhenAuthorRequestsOwnPost()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();

            var role = new Role("Author");

            var author = new User(
                "João",
                "Silva",
                "joao@email.com",
                "password-hash",
                role.Id);

            typeof(User)
                .GetProperty(nameof(User.Role))!
                .SetValue(author, role);

            var category = new Category("Technology");

            var tag1 = new Tag("C#");
            var tag2 = new Tag("ASP.NET");

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                author.Id,
                category.Id);

            typeof(Post)
                .GetProperty(nameof(Post.Author))!
                .SetValue(post, author);

            typeof(Post)
                .GetProperty(nameof(Post.Category))!
                .SetValue(post, category);

            post.SetTags([tag1.Id, tag2.Id]);

            foreach (var postTag in post.PostTags)
            {
                var tag = postTag.TagId == tag1.Id ? tag1 : tag2;

                typeof(PostTag)
                    .GetProperty(nameof(PostTag.Tag))!
                    .SetValue(postTag, tag);
            }

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new GetPostByIdHandler(postRepository);

            // Act
            var result = await handler.HandleAsync(
                post.Id,
                author.Id,
                false);

            // Assert
            Assert.Equal(post.Id, result.Id);
            Assert.Equal(post.Title, result.Title);
            Assert.Equal(post.Slug, result.Slug);
            Assert.Equal(post.Summary, result.Summary);
            Assert.Equal(post.Content, result.Content);
            Assert.Equal(post.IsPublished, result.IsPublished);
            Assert.Equal(post.PublishedAt, result.PublishedAt);
            Assert.Equal(author.Id, result.AuthorId);
            Assert.Equal("João Silva", result.AuthorName);
            Assert.Equal(category.Id, result.CategoryId);
            Assert.Equal(category.Name, result.CategoryName);

            Assert.Equal(2, result.Tags.Count);
            Assert.Contains("C#", result.Tags);
            Assert.Contains("ASP.NET", result.Tags);

            await postRepository
                .Received(1)
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldReturnPost_WhenAdminRequestsPostFromAnotherAuthor()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();

            var role = new Role("Author");

            var author = new User(
                "João",
                "Silva",
                "joao@email.com",
                "password-hash",
                role.Id);

            var category = new Category("Technology");

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                author.Id,
                category.Id);

            typeof(Post)
                .GetProperty(nameof(Post.Author))!
                .SetValue(post, author);

            typeof(Post)
                .GetProperty(nameof(Post.Category))!
                .SetValue(post, category);

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var adminId = Guid.NewGuid();

            var handler = new GetPostByIdHandler(postRepository);

            // Act
            var result = await handler.HandleAsync(
                post.Id,
                adminId,
                true);

            // Assert
            Assert.Equal(post.Id, result.Id);
            Assert.Equal(author.Id, result.AuthorId);
            Assert.Equal("João Silva", result.AuthorName);

            await postRepository
                .Received(1)
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenUserIsNotAuthorOrAdmin()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();

            var role = new Role("Author");

            var author = new User(
                "João",
                "Silva",
                "joao@email.com",
                "password-hash",
                role.Id);

            var category = new Category("Technology");

            var post = new Post(
                "My first post",
                "Post summary",
                "Post content",
                author.Id,
                category.Id);

            var anotherUserId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>())
                .Returns(post);

            var handler = new GetPostByIdHandler(postRepository);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(post.Id, anotherUserId, false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            await postRepository
                .Received(1)
                .GetByIdAsync(post.Id, Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenPostDoesNotExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();
            var postId = Guid.NewGuid();

            postRepository
                .GetByIdAsync(postId, Arg.Any<CancellationToken>())
                .Returns((Post?)null);

            var handler = new GetPostByIdHandler(postRepository);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(postId, Guid.NewGuid(), false));

            // Assert
            Assert.Equal("Post was not found.", exception.Message);

            await postRepository
                .Received(1)
                .GetByIdAsync(postId, Arg.Any<CancellationToken>());
        }

    }
}
