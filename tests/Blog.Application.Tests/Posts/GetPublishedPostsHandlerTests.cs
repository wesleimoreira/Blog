using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Models;
using Blog.Application.Features.Posts.GetPublishedPosts;
using Blog.Domain.Entities;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace Blog.Application.Tests.Posts
{
    public class GetPublishedPostsHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnPublishedPosts_WhenPostsExist()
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
            var tag = new Tag("C#");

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

            post.SetTags([tag.Id]);

            foreach (var postTag in post.PostTags)
            {
                typeof(PostTag)
                    .GetProperty(nameof(PostTag.Tag))!
                    .SetValue(postTag, tag);
            }

            post.Publish();

            var page = 1;
            var pageSize = 10;

            var pagedPosts = new PagedResult<Post>(
                [post],
                page,
                pageSize,
                1);

            postRepository
                .GetPublishedAsync(
                    page,
                    pageSize,
                    null,
                    null,
                    null,
                    Arg.Any<CancellationToken>())
                .Returns(pagedPosts);

            var handler = new GetPublishedPostsHandler(postRepository);

            // Act
            var result = await handler.HandleAsync(page, pageSize);

            // Assert
            Assert.Single(result.Items);

            var response = result.Items.First();

            Assert.Equal(post.Id, response.Id);
            Assert.Equal(post.Title, response.Title);
            Assert.Equal(post.Slug, response.Slug);
            Assert.Equal(post.Summary, response.Summary);
            Assert.Equal(post.PublishedAt, response.PublishedAt);
            Assert.Equal(author.Id, response.AuthorId);
            Assert.Equal("João Silva", response.AuthorName);
            Assert.Equal(category.Id, response.CategoryId);
            Assert.Equal(category.Name, response.CategoryName);

            Assert.Single(response.Tags);
            Assert.Contains("C#", response.Tags);

            Assert.Equal(page, result.Page);
            Assert.Equal(pageSize, result.PageSize);
            Assert.Equal(1, result.TotalCount);

            await postRepository
                .Received(1)
                .GetPublishedAsync(
                    page,
                    pageSize,
                    null,
                    null,
                    null,
                    Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldReturnEmptyList_WhenNoPublishedPostsExist()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();

            var page = 1;
            var pageSize = 10;

            var pagedPosts = new PagedResult<Post>(
                [],
                page,
                pageSize,
                0);

            postRepository
                .GetPublishedAsync(
                    page,
                    pageSize,
                    null,
                    null,
                    null,
                    Arg.Any<CancellationToken>())
                .Returns(pagedPosts);

            var handler = new GetPublishedPostsHandler(postRepository);

            // Act
            var result = await handler.HandleAsync(page, pageSize);

            // Assert
            Assert.Empty(result.Items);
            Assert.Equal(page, result.Page);
            Assert.Equal(pageSize, result.PageSize);
            Assert.Equal(0, result.TotalCount);

            await postRepository
                .Received(1)
                .GetPublishedAsync(
                    page,
                    pageSize,
                    null,
                    null,
                    null,
                    Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldPassFiltersToRepository()
        {
            // Arrange
            var postRepository = Substitute.For<IPostRepository>();

            var page = 2;
            var pageSize = 5;
            var categoryId = Guid.NewGuid();
            var tagId = Guid.NewGuid();
            var search = "ASP.NET";

            postRepository
                .GetPublishedAsync(
                    page,
                    pageSize,
                    categoryId,
                    tagId,
                    search,
                    Arg.Any<CancellationToken>())
                .Returns(new PagedResult<Post>(
                    [],
                    page,
                    pageSize,
                    0));

            var handler = new GetPublishedPostsHandler(postRepository);

            // Act
            await handler.HandleAsync(
                page,
                pageSize,
                categoryId,
                tagId,
                search);

            // Assert
            await postRepository
                .Received(1)
                .GetPublishedAsync(
                    page,
                    pageSize,
                    categoryId,
                    tagId,
                    search,
                    Arg.Any<CancellationToken>());
        }

    }
}
