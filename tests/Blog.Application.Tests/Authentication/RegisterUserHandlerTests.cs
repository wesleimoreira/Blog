using Blog.Application.Abstractions.Authentication;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Repositories;
using Blog.Application.Common.Exceptions;
using Blog.Application.Features.Users.RegisterUser;
using Blog.Domain.Entities;
using NSubstitute;

namespace Blog.Application.Tests.Authentication
{
    public class RegisterUserHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldRegisterUser_WhenRequestIsValid()
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var roleRepository = Substitute.For<IRoleRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RegisterUserValidator();

            var readerRole = new Role("Reader");

            var request = new RegisterUserRequest(
                "John",
                "Silva",
                "john@email.com",
                "password123");

            userRepository
                .ExistsByEmailAsync(request.Email, Arg.Any<CancellationToken>())
                .Returns(false);

            roleRepository
                .GetByNameAsync("Reader", Arg.Any<CancellationToken>())
                .Returns(readerRole);

            passwordHasher
                .Hash(request.Password)
                .Returns("hashed-password");

            User? createdUser = null;

            userRepository
                .AddAsync(Arg.Do<User>(user => createdUser = user), Arg.Any<CancellationToken>())
                .Returns(Task.CompletedTask);

            var handler = new RegisterUserHandler(
                userRepository,
                roleRepository,
                passwordHasher,
                unitOfWork,
                validator);

            // Act
            var result = await handler.HandleAsync(request);

            // Assert
            Assert.NotEqual(Guid.Empty, result);
            Assert.NotNull(createdUser);

            Assert.Equal(result, createdUser.Id);
            Assert.Equal("John", createdUser.FirstName);
            Assert.Equal("Silva", createdUser.LastName);
            Assert.Equal("john@email.com", createdUser.Email);
            Assert.Equal("hashed-password", createdUser.PasswordHash);
            Assert.Equal(readerRole.Id, createdUser.RoleId);

            passwordHasher.Received(1).Hash(request.Password);

            await userRepository
                .Received(1)
                .AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());

            await unitOfWork
                .Received(1)
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowConflictException_WhenEmailAlreadyExists()
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var roleRepository = Substitute.For<IRoleRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RegisterUserValidator();

            var request = new RegisterUserRequest(
                "John",
                "Silva",
                "john@email.com",
                "password123");

            userRepository
                .ExistsByEmailAsync(request.Email, Arg.Any<CancellationToken>())
                .Returns(true);

            var handler = new RegisterUserHandler(
                userRepository,
                roleRepository,
                passwordHasher,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Equal("A user with this email already exists.", exception.Message);

            await roleRepository.DidNotReceive()
                .GetByNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());

            passwordHasher.DidNotReceive()
                .Hash(Arg.Any<string>());

            await userRepository.DidNotReceive()
                .AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Fact]
        public async Task HandleAsync_ShouldThrowNotFoundException_WhenReaderRoleDoesNotExist()
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var roleRepository = Substitute.For<IRoleRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RegisterUserValidator();

            var request = new RegisterUserRequest(
                "John",
                "Silva",
                "john@email.com",
                "password123");

            userRepository
                .ExistsByEmailAsync(request.Email, Arg.Any<CancellationToken>())
                .Returns(false);

            roleRepository
                .GetByNameAsync("Reader", Arg.Any<CancellationToken>())
                .Returns((Role?)null);

            var handler = new RegisterUserHandler(
                userRepository,
                roleRepository,
                passwordHasher,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<NotFoundException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Equal("Reader role was not found.", exception.Message);

            passwordHasher.DidNotReceive()
                .Hash(Arg.Any<string>());

            await userRepository.DidNotReceive()
                .AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Theory]
        [InlineData("", "Silva", "john@email.com", "password123", "FirstName")]
        [InlineData("John", "", "john@email.com", "password123", "LastName")]
        [InlineData("John", "Silva", "", "password123", "Email")]
        [InlineData("John", "Silva", "invalid-email", "password123", "Email")]
        [InlineData("John", "Silva", "john@email.com", "", "Password")]
        [InlineData("John", "Silva", "john@email.com", "1234567", "Password")]
        public async Task HandleAsync_ShouldThrowValidationException_WhenRequestIsInvalid(string firstName, string lastName, string email, string password, string expectedProperty)
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var roleRepository = Substitute.For<IRoleRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RegisterUserValidator();

            var request = new RegisterUserRequest(
                firstName,
                lastName,
                email,
                password);

            var handler = new RegisterUserHandler(
                userRepository,
                roleRepository,
                passwordHasher,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Contains(expectedProperty, exception.Errors.Keys);

            await userRepository.DidNotReceive()
                .ExistsByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());

            passwordHasher.DidNotReceive()
                .Hash(Arg.Any<string>());

            await userRepository.DidNotReceive()
                .AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


        [Theory]
        [InlineData("FirstName")]
        [InlineData("LastName")]
        [InlineData("Email")]
        [InlineData("Password")]
        public async Task HandleAsync_ShouldThrowValidationException_WhenFieldExceedsMaximumLength(string field)
        {
            // Arrange
            var userRepository = Substitute.For<IUserRepository>();
            var roleRepository = Substitute.For<IRoleRepository>();
            var passwordHasher = Substitute.For<IPasswordHasher>();
            var unitOfWork = Substitute.For<IUnitOfWork>();

            var validator = new RegisterUserValidator();

            var firstName = "John";
            var lastName = "Silva";
            var email = "john@email.com";
            var password = "password123";

            switch (field)
            {
                case "FirstName":
                    firstName = new string('A', 101);
                    break;

                case "LastName":
                    lastName = new string('A', 101);
                    break;

                case "Email":
                    email = $"{new string('a', 247)}@test.com";
                    break;

                case "Password":
                    password = new string('A', 101);
                    break;
            }

            var request = new RegisterUserRequest(
                firstName,
                lastName,
                email,
                password);

            var handler = new RegisterUserHandler(
                userRepository,
                roleRepository,
                passwordHasher,
                unitOfWork,
                validator);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => handler.HandleAsync(request));

            // Assert
            Assert.Contains(field, exception.Errors.Keys);

            await userRepository.DidNotReceive()
                .ExistsByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());

            passwordHasher.DidNotReceive()
                .Hash(Arg.Any<string>());

            await userRepository.DidNotReceive()
                .AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());

            await unitOfWork.DidNotReceive()
                .SaveChangesAsync(Arg.Any<CancellationToken>());
        }


    }
}
