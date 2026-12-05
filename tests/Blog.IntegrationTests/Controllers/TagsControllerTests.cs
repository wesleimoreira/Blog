using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence;
using Blog.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Blog.IntegrationTests.Controllers
{
    public class TagsControllerTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
    {
        [Fact]
        public async Task GetAll_ShouldReturnOk_WhenTagsExist()
        {
            // Arrange
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                dbContext.Tags.AddRange(
                    new Tag("Technology"),
                    new Tag("Programming"),
                    new Tag("Cloud"));

                await dbContext.SaveChangesAsync();
            }

            // Act
            var response = await fixture.Client.GetAsync("/api/tags");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.True(content.GetArrayLength() >= 3);

            Assert.Contains(content.EnumerateArray(), tag => tag.GetProperty("name").GetString() == "Technology");

            Assert.Contains(content.EnumerateArray(), tag => tag.GetProperty("name").GetString() == "Programming");

            Assert.Contains(content.EnumerateArray(), tag => tag.GetProperty("name").GetString() == "Cloud");
        }


        [Fact]
        public async Task GetById_ShouldReturnOk_WhenTagExists()
        {
            // Arrange
            var tagId = Guid.Empty;

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tag = new Tag("Integration Test Tag");

                dbContext.Tags.Add(tag);
                await dbContext.SaveChangesAsync();

                tagId = tag.Id;
            }

            // Act
            var response = await fixture.Client.GetAsync($"/api/tags/{tagId}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal(tagId, content.GetProperty("id").GetGuid());
            Assert.Equal("Integration Test Tag", content.GetProperty("name").GetString());
            Assert.Equal("integration-test-tag", content.GetProperty("slug").GetString());
        }


        [Fact]
        public async Task GetById_ShouldReturnNotFound_WhenTagDoesNotExist()
        {
            // Arrange
            var tagId = Guid.NewGuid();

            // Act
            var response = await fixture.Client.GetAsync($"/api/tags/{tagId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }


        [Fact]
        public async Task Create_ShouldReturnCreated_WhenRequestIsValid()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var tagName = $"Integration Tag {Guid.NewGuid():N}";

            var request = new
            {
                name = tagName
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync("/api/tags", request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();

            var tagId = content.GetProperty("id").GetGuid();

            Assert.NotEqual(Guid.Empty, tagId);

            Assert.NotNull(response.Headers.Location);

            // Verifica persistência no banco
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tag = await dbContext.Tags.FirstAsync(x => x.Id == tagId);

                Assert.Equal(tagName, tag.Name);
                Assert.Equal(tagName.ToLowerInvariant().Replace(" ", "-"), tag.Slug);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }



        [Fact]
        public async Task Create_ShouldReturnConflict_WhenTagAlreadyExists()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var tagName = $"Integration Tag {Guid.NewGuid():N}";

            var request = new
            {
                name = tagName
            };

            // Primeiro cadastro
            var firstResponse = await fixture.Client.PostAsJsonAsync("/api/tags", request);

            // Segundo cadastro com o mesmo nome
            var secondResponse = await fixture.Client.PostAsJsonAsync("/api/tags", request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

            // Verifica se existe somente uma Tag com esse Slug
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var slug = tagName.ToLowerInvariant().Replace(" ", "-");

                var tagCount = await dbContext.Tags.CountAsync(x => x.Slug == slug);

                Assert.Equal(1, tagCount);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Update_ShouldReturnNoContent_WhenRequestIsValid()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Cria uma Tag
            var tagId = Guid.Empty;
            var originalName = $"Old Tag {Guid.NewGuid():N}";

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tag = new Tag(originalName);

                dbContext.Tags.Add(tag);

                await dbContext.SaveChangesAsync();

                tagId = tag.Id;
            }

            var request = new
            {
                name = "Updated Tag"
            };

            // Act
            var response = await fixture.Client.PutAsJsonAsync($"/api/tags/{tagId}", request);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            // Verifica a atualização no banco
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var updatedTag = await dbContext.Tags.FirstAsync(x => x.Id == tagId);

                Assert.Equal("Updated Tag", updatedTag.Name);
                Assert.Equal("updated-tag", updatedTag.Slug);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }

        [Fact]
        public async Task Update_ShouldReturnNotFound_WhenTagDoesNotExist()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var request = new
            {
                name = "Updated Tag"
            };

            // Act
            var response = await fixture.Client.PutAsJsonAsync($"/api/tags/{Guid.NewGuid()}", request);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Update_ShouldReturnConflict_WhenTagNameAlreadyExists()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Cria duas Tags
            Guid tagId;

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tagToUpdate = new Tag("Old Tag");
                var existingTag = new Tag("Existing Tag");

                dbContext.Tags.AddRange(tagToUpdate, existingTag);
                await dbContext.SaveChangesAsync();

                tagId = tagToUpdate.Id;
            }

            var request = new
            {
                name = "Existing Tag"
            };

            // Act
            var response = await fixture.Client.PutAsJsonAsync($"/api/tags/{tagId}", request);

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            // Verifica que a Tag original não foi alterada
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tag = await dbContext.Tags.FirstAsync(x => x.Id == tagId);

                Assert.Equal("Old Tag", tag.Name);
                Assert.Equal("old-tag", tag.Slug);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Delete_ShouldReturnNoContent_WhenTagHasNoPosts()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Cria uma Tag
            var tagId = Guid.Empty;

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tag = new Tag($"Delete Tag {Guid.NewGuid():N}");

                dbContext.Tags.Add(tag);

                await dbContext.SaveChangesAsync();

                tagId = tag.Id;
            }

            // Act
            var response = await fixture.Client.DeleteAsync($"/api/tags/{tagId}");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var deletedTag = await dbContext.Tags.FirstOrDefaultAsync(x => x.Id == tagId);

                Assert.Null(deletedTag);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Delete_ShouldReturnConflict_WhenTagIsAssociatedWithPost()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register",
            new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            });

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            Guid authorId;
            Guid categoryId;
            Guid tagId;
            Guid postId;

            // Promove o usuário para Admin e prepara os dados
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");

                authorId = await dbContext.Users
                    .Where(x => x.Email == email)
                    .Select(x => x.Id)
                    .FirstAsync();

                var category = new Category($"Category {Guid.NewGuid():N}");

                var tag = new Tag($"Tag {Guid.NewGuid():N}");

                dbContext.Categories.Add(category);
                dbContext.Tags.Add(tag);

                await dbContext.SaveChangesAsync();

                categoryId = category.Id;
                tagId = tag.Id;

                var post = new Post(
                    $"Post {Guid.NewGuid():N}",
                    "Post summary",
                    "Post content",
                    authorId,
                    categoryId);

                dbContext.Posts.Add(post);

                await dbContext.SaveChangesAsync();

                postId = post.Id;

                var postTag = new PostTag(postId, tagId);

                dbContext.PostTags.Add(postTag);

                await dbContext.SaveChangesAsync();
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Act
            var response = await fixture.Client.DeleteAsync($"/api/tags/{tagId}");

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var tagExists = await dbContext.Tags.AnyAsync(x => x.Id == tagId);

                var postTagExists = await dbContext.PostTags.AnyAsync(x => x.PostId == postId && x.TagId == tagId);

                Assert.True(tagExists);
                Assert.True(postTagExists);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


    }
}
