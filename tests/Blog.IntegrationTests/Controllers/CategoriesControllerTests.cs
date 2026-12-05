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
    public class CategoriesControllerTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
    {
        [Fact]
        public async Task GetAll_ShouldReturnOk_WhenCategoriesExist()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerRequest = new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            };

            var registerResponse = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                registerRequest);

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Promove o usuário para Admin
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<BlogDbContext>();

                var adminRoleId = await dbContext.Roles
                    .Where(x => x.Name == "Admin")
                    .Select(x => x.Id)
                    .FirstAsync();

                await dbContext.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE Users SET RoleId = {adminRoleId} WHERE Email = {email}");
            }

            // Login
            var loginResponse = await fixture.Client.PostAsJsonAsync(
                "/api/auth/login",
                new { email, password });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginContent = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();

            var accessToken = loginContent
                .GetProperty("data")
                .GetProperty("accessToken")
                .GetString();

            Assert.False(string.IsNullOrWhiteSpace(accessToken));

            fixture.Client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            // Cria categoria
            var categoryRequest = new
            {
                name = $"Technology {Guid.NewGuid():N}",
                description = "Technology articles"
            };

            var createResponse = await fixture.Client.PostAsJsonAsync(
                "/api/categories",
                categoryRequest);

            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            // Act
            var response = await fixture.Client.GetAsync("/api/categories");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal(JsonValueKind.Array, content.ValueKind);

            var category = content.EnumerateArray()
                .FirstOrDefault(x =>
                    x.GetProperty("name").GetString() == categoryRequest.name);

            Assert.NotEqual(JsonValueKind.Undefined, category.ValueKind);

            Assert.Equal(categoryRequest.name, category.GetProperty("name").GetString());
            Assert.Equal(categoryRequest.description, category.GetProperty("description").GetString());

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task GetById_ShouldReturnOk_WhenCategoryExists()
        {
            // Arrange
            var categoryName = $"Technology {Guid.NewGuid():N}";
            var categoryDescription = "Technology articles";

            // Cria a categoria pelo banco
            Guid categoryId;

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var category = new Category(categoryName, categoryDescription);

                await dbContext.Categories.AddAsync(category);
                await dbContext.SaveChangesAsync();

                categoryId = category.Id;
            }

            // Act
            var response = await fixture.Client.GetAsync($"/api/categories/{categoryId}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(content);

            var result = document.RootElement;

            Assert.Equal(categoryId, result.GetProperty("id").GetGuid());
            Assert.Equal(categoryName, result.GetProperty("name").GetString());
            Assert.Equal(categoryName.ToLowerInvariant().Replace(" ", "-"), result.GetProperty("slug").GetString());
            Assert.Equal(categoryDescription, result.GetProperty("description").GetString());
        }


        [Fact]
        public async Task GetById_ShouldReturnNotFound_WhenCategoryDoesNotExist()
        {
            // Arrange
            var categoryId = Guid.NewGuid();

            // Act
            var response = await fixture.Client.GetAsync($"/api/categories/{categoryId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }


        [Fact]
        public async Task Create_ShouldReturnCreated_WhenRequestIsValid()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerRequest = new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            };

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register", registerRequest);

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

            Assert.False(string.IsNullOrWhiteSpace(accessToken));

            fixture.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var request = new
            {
                name = $"Technology {Guid.NewGuid():N}",
                description = "Technology articles"
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync("/api/categories", request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();

            var categoryId = content.GetProperty("id").GetGuid();

            Assert.NotEqual(Guid.Empty, categoryId);

            // Verifica a persistência no banco
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var category = await dbContext.Categories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == categoryId);

                Assert.NotNull(category);
                Assert.Equal(request.name, category.Name);
                Assert.Equal(request.name.ToLowerInvariant().Replace(" ", "-"), category.Slug);
                Assert.Equal(request.description, category.Description);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Create_ShouldReturnConflict_WhenCategoryAlreadyExists()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerRequest = new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            };

            var registerResponse = await fixture.Client.PostAsJsonAsync("/api/users/register", registerRequest);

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

            var categoryName = $"Technology {Guid.NewGuid():N}";

            var request = new
            {
                name = categoryName,
                description = "Technology articles"
            };

            // Primeiro cadastro
            var firstResponse = await fixture.Client.PostAsJsonAsync("/api/categories", request);

            // Segundo cadastro com o mesmo nome
            var secondResponse = await fixture.Client.PostAsJsonAsync("/api/categories", request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

            // Verifica se existe somente uma categoria com esse slug
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var slug = categoryName.ToLowerInvariant().Replace(" ", "-");

                var categoryCount = await dbContext.Categories.CountAsync(x => x.Slug == slug);

                Assert.Equal(1, categoryCount);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Update_ShouldReturnNoContent_WhenRequestIsValid()
        {
            // Arrange
            var email = $"admin.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerResponse = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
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

            // Cria uma categoria diretamente no banco
            var categoryId = Guid.NewGuid();

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var category = new Category("Old Category", "Old description");

                dbContext.Categories.Add(category);
                await dbContext.SaveChangesAsync();

                categoryId = category.Id;
            }

            var request = new
            {
                name = "Updated Category",
                description = "Updated description"
            };

            // Act
            var response = await fixture.Client.PutAsJsonAsync($"/api/categories/{categoryId}", request);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var updatedCategory = await dbContext.Categories.FirstAsync(x => x.Id == categoryId);

                Assert.Equal("Updated Category", updatedCategory.Name);
                Assert.Equal("updated-category", updatedCategory.Slug);
                Assert.Equal("Updated description", updatedCategory.Description);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Update_ShouldReturnNotFound_WhenCategoryDoesNotExist()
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

            var categoryId = Guid.NewGuid();

            var request = new
            {
                name = "Updated Category",
                description = "Updated description"
            };

            // Act
            var response = await fixture.Client.PutAsJsonAsync($"/api/categories/{categoryId}", request);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Update_ShouldReturnConflict_WhenCategoryNameAlreadyExists()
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

            var categoryId = Guid.Empty;
            var existingCategoryName = $"Technology {Guid.NewGuid():N}";

            // Cria duas categorias
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var categoryToUpdate = new Category("Old Category");
                var existingCategory = new Category(existingCategoryName);

                dbContext.Categories.AddRange(categoryToUpdate, existingCategory);
                await dbContext.SaveChangesAsync();

                categoryId = categoryToUpdate.Id;
            }

            var request = new
            {
                name = existingCategoryName,
                description = "Updated description"
            };

            // Act
            var response = await fixture.Client.PutAsJsonAsync($"/api/categories/{categoryId}", request);

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            // Verifica que a categoria original não foi alterada
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var category = await dbContext.Categories.FirstAsync(x => x.Id == categoryId);

                Assert.Equal("Old Category", category.Name);
                Assert.Equal("old-category", category.Slug);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Delete_ShouldReturnNoContent_WhenCategoryExists()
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

            // Cria uma categoria
            var categoryId = Guid.Empty;

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var category = new Category("Category to Delete");

                dbContext.Categories.Add(category);
                await dbContext.SaveChangesAsync();

                categoryId = category.Id;
            }

            // Act
            var response = await fixture.Client.DeleteAsync($"/api/categories/{categoryId}");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var categoryExists = await dbContext.Categories.AnyAsync(x => x.Id == categoryId);

                Assert.False(categoryExists);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Delete_ShouldReturnNotFound_WhenCategoryDoesNotExist()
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

            var categoryId = Guid.NewGuid();

            // Act
            var response = await fixture.Client.DeleteAsync($"/api/categories/{categoryId}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }


        [Fact]
        public async Task Delete_ShouldReturnConflict_WhenCategoryHasAssociatedPosts()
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

            // Cria categoria e post associados
            var categoryId = Guid.Empty;
            var postId = Guid.Empty;

            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var userId = await dbContext.Users
                    .Where(x => x.Email == email)
                    .Select(x => x.Id)
                    .FirstAsync();

                var category = new Category("Category With Posts");

                dbContext.Categories.Add(category);
                await dbContext.SaveChangesAsync();

                var post = new Post(
                    "Integration Test Post",
                    "Post summary",
                    "Post content",
                    userId,
                    category.Id);

                dbContext.Posts.Add(post);
                await dbContext.SaveChangesAsync();

                categoryId = category.Id;
                postId = post.Id;
            }

            // Act
            var response = await fixture.Client.DeleteAsync($"/api/categories/{categoryId}");

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            // Verifica que a categoria e o post continuam no banco
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

                var categoryExists = await dbContext.Categories.AnyAsync(x => x.Id == categoryId);

                var postExists = await dbContext.Posts.AnyAsync(x => x.Id == postId);

                Assert.True(categoryExists);
                Assert.True(postExists);
            }

            fixture.Client.DefaultRequestHeaders.Authorization = null;
        }

    }
}
