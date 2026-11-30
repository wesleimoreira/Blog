using Blog.Infrastructure.Persistence;
using Blog.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Blog.IntegrationTests.Controllers
{
    public class AuthControllerTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
    {
        [Fact]
        public async Task Login_ShouldReturnOk_WhenCredentialsAreValid()
        {
            // Arrange
            var email = $"joao.{Guid.NewGuid():N}@email.com";
            var password = "StrongPassword@123";

            var registerRequest = new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password
            };

            // Cadastra o usuário
            var registerResponse = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                registerRequest);

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            var loginRequest = new
            {
                email,
                password
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/auth/login",
                loginRequest);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(content);

            var root = document.RootElement;

            Assert.True(root.GetProperty("success").GetBoolean());

            Assert.Equal(
                "Login successful.",
                root.GetProperty("message").GetString());

            var data = root.GetProperty("data");

            Assert.False(string.IsNullOrWhiteSpace(
                data.GetProperty("accessToken").GetString()));

            Assert.False(string.IsNullOrWhiteSpace(
                data.GetProperty("refreshToken").GetString()));

            Assert.True(data.GetProperty("expiresAt").GetDateTime() > DateTime.UtcNow);

            Assert.True(data.GetProperty("refreshTokenExpiresAt").GetDateTime() > DateTime.UtcNow);

            Assert.NotEqual(Guid.Empty, data.GetProperty("userId").GetGuid());

            Assert.Equal("João", data.GetProperty("firstName").GetString());
            Assert.Equal("Silva", data.GetProperty("lastName").GetString());
            Assert.Equal(email, data.GetProperty("email").GetString());
            Assert.Equal("Reader", data.GetProperty("role").GetString());

            // Verifica a persistência do refresh token
            using var scope = fixture.Factory.Services.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<BlogDbContext>();

            var userId = data.GetProperty("userId").GetGuid();

            var refreshTokenCount = await dbContext.RefreshTokens
                .CountAsync(x => x.UserId == userId);

            Assert.Equal(1, refreshTokenCount);
        }


        [Fact]
        public async Task Login_ShouldReturnUnauthorized_WhenPasswordIsIncorrect()
        {
            // Arrange
            var email = $"joao.{Guid.NewGuid():N}@email.com";

            var registerRequest = new
            {
                firstName = "João",
                lastName = "Silva",
                email,
                password = "StrongPassword@123"
            };

            await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                registerRequest);

            var loginRequest = new
            {
                email,
                password = "WrongPassword@123"
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/auth/login",
                loginRequest);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_ShouldReturnUnauthorized_WhenUserDoesNotExist()
        {
            // Arrange
            var loginRequest = new
            {
                email = $"unknown.{Guid.NewGuid():N}@email.com",
                password = "StrongPassword@123"
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/auth/login",
                loginRequest);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }


        [Theory]
        [InlineData("", "StrongPassword@123")]
        [InlineData("email-invalido", "StrongPassword@123")]
        [InlineData("joao@email.com", "")]        
        public async Task Login_ShouldReturnBadRequest_WhenRequestIsInvalid(string email, string password)
        {
            // Arrange
            var request = new
            {
                email,
                password
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/auth/login",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

    }
}
