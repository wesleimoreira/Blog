using Blog.Infrastructure.Persistence;
using Blog.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Blog.IntegrationTests.Controllers
{
    public class UsersControllerTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
    {
        [Fact]
        public async Task Register_ShouldReturnCreated_WhenRequestIsValid()
        {
            // Arrange
            var request = new
            {
                firstName = "João",
                lastName = "Silva",
                email = $"joao.{Guid.NewGuid():N}@email.com",
                password = "StrongPassword@123"
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            var content = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(content);

            var root = document.RootElement;

            Assert.True(root.GetProperty("success").GetBoolean());

            Assert.Equal(
                "User registered successfully.",
                root.GetProperty("message").GetString());

            Assert.NotEqual(JsonValueKind.Undefined, root.GetProperty("data").GetProperty("id").ValueKind);

            // Assert database persistence
            using var scope = fixture.Factory.Services.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<BlogDbContext>();

            var user = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == request.email);

            Assert.NotNull(user);
            Assert.Equal(request.firstName, user.FirstName);
            Assert.Equal(request.lastName, user.LastName);
            Assert.Equal(request.email, user.Email);

        }


        [Fact]
        public async Task Register_ShouldReturnConflict_WhenEmailAlreadyExists()
        {
            // Arrange
            var request = new
            {
                firstName = "João",
                lastName = "Silva",
                email = $"joao.{Guid.NewGuid():N}@email.com",
                password = "StrongPassword@123"
            };

            // Act - Primeiro cadastro
            var firstResponse = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                request);

            // Act - Segundo cadastro com o mesmo e-mail
            var secondResponse = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

            Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

            // Verifica se existe somente um usuário com esse e-mail
            using var scope = fixture.Factory.Services.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<BlogDbContext>();

            var userCount = await dbContext.Users
                .CountAsync(x => x.Email == request.email);

            Assert.Equal(1, userCount);
        }



        [Theory]
        [InlineData("", "Silva", "joao@email.com", "StrongPassword@123")]
        [InlineData("João", "", "joao@email.com", "StrongPassword@123")]
        [InlineData("João", "Silva", "", "StrongPassword@123")]
        [InlineData("João", "Silva", "email-invalido", "StrongPassword@123")]
        [InlineData("João", "Silva", "joao@email.com", "123")]
        public async Task Register_ShouldReturnBadRequest_WhenRequestIsInvalid(string firstName, string lastName, string email, string password)
        {
            // Arrange
            var request = new
            {
                firstName,
                lastName,
                email,
                password
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }



        [Theory]
        [InlineData(101, 10, 20, 20)]
        [InlineData(10, 101, 20, 20)]
        [InlineData(10, 10, 256, 20)]
        [InlineData(10, 10, 20, 101)]
        public async Task Register_ShouldReturnBadRequest_WhenFieldsExceedMaximumLength(int firstNameLength, int lastNameLength, int emailLength, int passwordLength)
        {
            // Arrange
            var emailSuffix = "@email.com";

            var request = new
            {
                firstName = new string('A', firstNameLength),
                lastName = new string('B', lastNameLength),
                email = $"{new string('a', emailLength - emailSuffix.Length)}{emailSuffix}",
                password = new string('P', passwordLength)
            };

            // Act
            var response = await fixture.Client.PostAsJsonAsync(
                "/api/users/register",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

    }
}
