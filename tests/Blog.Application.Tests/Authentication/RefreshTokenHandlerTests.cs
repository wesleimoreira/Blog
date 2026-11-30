using Blog.Application.Abstractions.Authentication;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Authentication.Refresh;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Authentication
{
    public class RefreshTokenHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldRotateRefreshToken_WhenRequestIsValid()
        {
            // Arrange
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RefreshTokenValidator();

            var role = new Role("Reader");

            var user = new User(
                "John",
                "Silva",
                "john@email.com",
                "hashed-password",
                Guid.NewGuid());

            typeof(User)
                .GetProperty(nameof(User.Role))!
                .SetValue(user, role);

            var storedToken = new RefreshToken(
                user.Id,
                "old-hash",
                DateTime.UtcNow.AddDays(7));

            typeof(RefreshToken)
                .GetProperty(nameof(RefreshToken.User))!
                .SetValue(storedToken, user);

            var request = new RefreshTokenRequest("old-refresh-token");

            refreshTokenService
                .HashToken("old-refresh-token")
                .Returns("old-hash");

            refreshTokenService
                .HashToken("new-refresh-token")
                .Returns("new-hash");

            refreshTokenRepository
                .GetByTokenHashAsync("old-hash", Arg.Any<CancellationToken>())
                .Returns(storedToken);

            jwtTokenGenerator
                .GenerateToken(user)
                .Returns(new AccessTokenResult(
                    "new-access-token",
                    DateTime.UtcNow.AddMinutes(15)));

            refreshTokenService
                .GenerateToken()
                .Returns(new RefreshTokenResult(
                    "new-refresh-token",
                    DateTime.UtcNow.AddDays(7)));

            var handler = new RefreshTokenHandler(
                refreshTokenRepository,
                refreshTokenService,
                jwtTokenGenerator,
                unitOfWork,
                validator);

            // Act
            var result = await handler.HandleAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("new-access-token", result.AccessToken);
            Assert.Equal("new-refresh-token", result.RefreshToken);
            Assert.Equal(user.Id, result.UserId);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal("Reader", result.Role);

            Assert.NotNull(storedToken.RevokedAt);

            await refreshTokenRepository
                .Received(1)
                .AddAsync(
                    Arg.Is<RefreshToken>(token =>
                        token.UserId == user.Id &&
                        token.TokenHash == "new-hash"),
                    Arg.Any<CancellationToken>());

            await unitOfWork
                .Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowUnauthorizedException_WhenRefreshTokenDoesNotExist()
        {
            // Arrange
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RefreshTokenValidator();

            refreshTokenService
                .HashToken("invalid-refresh-token")
                .Returns("invalid-hash");

            refreshTokenRepository
                .GetByTokenHashAsync("invalid-hash", Arg.Any<CancellationToken>())
                .Returns((RefreshToken?)null);

            var handler = new RefreshTokenHandler(
                refreshTokenRepository,
                refreshTokenService,
                jwtTokenGenerator,
                unitOfWork,
                validator);

            var request = new RefreshTokenRequest("invalid-refresh-token");

            // Act
            var exception = await Assert.ThrowsAsync<UnauthorizedException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Equal("Invalid or expired refresh token.", exception.Message);

            jwtTokenGenerator.DidNotReceive()
                .GenerateToken(Arg.Any<User>());

            refreshTokenService.DidNotReceive()
                .GenerateToken();

            await refreshTokenRepository.DidNotReceive()
                .AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Theory]
        [InlineData("revoked")]
        [InlineData("expired")]
        public async Task HandleAsync_ShouldThrowUnauthorizedException_WhenRefreshTokenIsInactive(string scenario)
        {
            // Arrange
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RefreshTokenValidator();

            var storedToken = new RefreshToken(
                                     Guid.NewGuid(),
                                     "stored-hash",
                                     DateTime.UtcNow.AddDays(7));

            if (scenario == "revoked")
            {
                storedToken.Revoke();
            }
            else
            {
                typeof(RefreshToken)
                    .GetProperty(nameof(RefreshToken.ExpiresAt))!
                    .SetValue(storedToken, DateTime.UtcNow.AddMinutes(-1));
            }

            refreshTokenService
                .HashToken("old-refresh-token")
                .Returns("stored-hash");

            refreshTokenRepository
                .GetByTokenHashAsync("stored-hash", Arg.Any<CancellationToken>())
                .Returns(storedToken);

            var handler = new RefreshTokenHandler(
                refreshTokenRepository,
                refreshTokenService,
                jwtTokenGenerator,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<UnauthorizedException>(
                () => handler.HandleAsync(new RefreshTokenRequest("old-refresh-token")));

            // Assert
            Assert.Equal("Invalid or expired refresh token.", exception.Message);
            Assert.False(storedToken.IsActive);

            jwtTokenGenerator.DidNotReceive()
                .GenerateToken(Arg.Any<User>());

            refreshTokenService.DidNotReceive()
                .GenerateToken();

            await refreshTokenRepository.DidNotReceive()
                .AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowUnauthorizedException_WhenUserDoesNotExist()
        {
            // Arrange
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RefreshTokenValidator();

            var storedToken = new RefreshToken(
                Guid.NewGuid(),
                "stored-hash",
                DateTime.UtcNow.AddDays(7));

            refreshTokenService
                .HashToken("old-refresh-token")
                .Returns("stored-hash");

            refreshTokenRepository
                .GetByTokenHashAsync("stored-hash", Arg.Any<CancellationToken>())
                .Returns(storedToken);

            var handler = new RefreshTokenHandler(
                refreshTokenRepository,
                refreshTokenService,
                jwtTokenGenerator,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<UnauthorizedException>(
                () => handler.HandleAsync(new RefreshTokenRequest("old-refresh-token")));

            // Assert
            Assert.Equal("Invalid or expired refresh token.", exception.Message);

            jwtTokenGenerator.DidNotReceive()
                .GenerateToken(Arg.Any<User>());

            refreshTokenService.DidNotReceive()
                .GenerateToken();

            await refreshTokenRepository.DidNotReceive()
                .AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowUnauthorizedException_WhenUserHasNoRole()
        {
            // Arrange
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RefreshTokenValidator();

            var user = new User(
                "John",
                "Silva",
                "john@email.com",
                "hashed-password",
                Guid.NewGuid());

            var storedToken = new RefreshToken(
                user.Id,
                "stored-hash",
                DateTime.UtcNow.AddDays(7));

            typeof(RefreshToken)
                .GetProperty(nameof(RefreshToken.User))!
                .SetValue(storedToken, user);

            refreshTokenService
                .HashToken("old-refresh-token")
                .Returns("stored-hash");

            refreshTokenRepository
                .GetByTokenHashAsync("stored-hash", Arg.Any<CancellationToken>())
                .Returns(storedToken);

            var handler = new RefreshTokenHandler(
                refreshTokenRepository,
                refreshTokenService,
                jwtTokenGenerator,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<UnauthorizedException>(
                () => handler.HandleAsync(new RefreshTokenRequest("old-refresh-token")));

            // Assert
            Assert.Equal("Invalid or expired refresh token.", exception.Message);

            jwtTokenGenerator.DidNotReceive()
                .GenerateToken(Arg.Any<User>());

            refreshTokenService.DidNotReceive()
                .GenerateToken();

            await refreshTokenRepository.DidNotReceive()
                .AddAsync(Arg.Any<RefreshToken>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }



        [Fact]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRefreshTokenIsEmpty()
        {
            // Arrange
            var refreshTokenRepository = Substitute.For<IRefreshTokenRepository>();
            var refreshTokenService = Substitute.For<IRefreshTokenService>();
            var jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RefreshTokenValidator();

            var handler = new RefreshTokenHandler(
                refreshTokenRepository,
                refreshTokenService,
                jwtTokenGenerator,
                unitOfWork,
                validator);

            var request = new RefreshTokenRequest(string.Empty);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Contains("RefreshToken", exception.Errors.Keys);

            refreshTokenService.DidNotReceive()
                .HashToken(Arg.Any<string>());

            await refreshTokenRepository.DidNotReceive()
                .GetByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }

    }
}
