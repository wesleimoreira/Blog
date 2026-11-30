using Blog.Application.Abstractions.Authentication;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Authentication.Login;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Authentication
{
    public class LoginHandlerValidationTests
    {

        [Fact]
        public async Task HandleAsync_ShouldAuthenticateUser_WhenCredentialsAreValid()
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new LoginValidator();

            var role = new Role("Reader");

            var user = new User(
                "John",
                "Silva",
                "john@email.com",
                "hashed-password",
                role.Id);

            // Configura a propriedade de navegação Role
            typeof(User)
                .GetProperty(nameof(User.Role))!
                .SetValue(user, role);

            var request = new LoginRequest(
                "john@email.com",
                "password123");

            var accessToken = new AccessTokenResult(
                "access-token",
                DateTime.UtcNow.AddMinutes(15));

            var refreshToken = new RefreshTokenResult(
                "refresh-token",
                DateTime.UtcNow.AddDays(7));

            userRepository
                .GetByEmailAsync(request.Email, Arg.Any<CancellationToken>())
                .Returns(user);

            passwordHasher
                .Verify(request.Password, user.PasswordHash)
                .Returns(true);

            jwtTokenGenerator
                .GenerateToken(user)
                .Returns(accessToken);

            refreshTokenService
                .GenerateToken()
                .Returns(refreshToken);

            refreshTokenService
                .HashToken(refreshToken.Token)
                .Returns("hashed-refresh-token");

            var handler = new LoginHandler(
                userRepository,
                passwordHasher,
                jwtTokenGenerator,
                validator,
                refreshTokenRepository,
                refreshTokenService,
                unitOfWork);

            // Act
            var result = await handler.HandleAsync(request);

            // Assert
            Assert.Equal(accessToken.AccessToken, result.AccessToken);
            Assert.Equal(refreshToken.Token, result.RefreshToken);
            Assert.Equal(user.Id, result.UserId);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal(role.Name, result.Role);

            await refreshTokenRepository.Received(1)
                .AddAsync(
                    Arg.Any<RefreshToken>(),
                    Arg.Any<CancellationToken>());

            await unitOfWork.Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowUnauthorizedException_WhenUserDoesNotExist()
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new LoginValidator();

            var request = new LoginRequest(
                "unknown@email.com",
                "password123");

            userRepository
                .GetByEmailAsync(request.Email, Arg.Any<CancellationToken>())
                .Returns((User?)null);

            var handler = new LoginHandler(
                userRepository,
                passwordHasher,
                jwtTokenGenerator,
                validator,
                refreshTokenRepository,
                refreshTokenService,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<UnauthorizedException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Equal("Invalid email or password.", exception.Message);

            passwordHasher.DidNotReceive()
                .Verify(Arg.Any<string>(), Arg.Any<string>());

            jwtTokenGenerator.DidNotReceive()
                .GenerateToken(Arg.Any<User>());

            await refreshTokenRepository.DidNotReceive()
                .AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowUnauthorizedException_WhenPasswordIsInvalid()
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new LoginValidator();

            var role = new Role("Reader");

            var user = new User(
                "John",
                "Silva",
                "john@email.com",
                "hashed-password",
                role.Id);

            typeof(User)
                .GetProperty(nameof(User.Role))!
                .SetValue(user, role);

            var request = new LoginRequest(
                "john@email.com",
                "wrong-password");

            userRepository
                .GetByEmailAsync(request.Email, Arg.Any<CancellationToken>())
                .Returns(user);

            passwordHasher
                .Verify(request.Password, user.PasswordHash)
                .Returns(false);

            var handler = new LoginHandler(
                userRepository,
                passwordHasher,
                jwtTokenGenerator,
                validator,
                refreshTokenRepository,
                refreshTokenService,
                unitOfWork);

            // Act
            var exception = await Assert.ThrowsAsync<UnauthorizedException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Equal("Invalid email or password.", exception.Message);

            jwtTokenGenerator.DidNotReceive()
                .GenerateToken(Arg.Any<User>());

            refreshTokenService.DidNotReceive()
                .GenerateToken();

            await refreshTokenRepository.DidNotReceive()
                .AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }
    }
}
