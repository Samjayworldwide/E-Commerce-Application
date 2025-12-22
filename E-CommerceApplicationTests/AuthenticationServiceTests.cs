using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Implementations;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;
using Microsoft.Extensions.Options;
using Moq;

namespace E_CommerceApplicationTests;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class AuthenticationServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IServiceBusPublisher> _busMock = new();
    private readonly Mock<ITokenGeneratorService> _tokenServiceMock = new();

    private AuthenticationService CreateService(ServiceBusSettings? settings = null)
    {
        var sbSettings = settings ?? new ServiceBusSettings
            { ConnectionString = "", PaymentQueueName = "", EmailQueueName = "email-queue" };
        var options = Options.Create(sbSettings);
        return new AuthenticationService(options, _userRepoMock.Object, _uowMock.Object, _busMock.Object,
            _tokenServiceMock.Object);
    }

    private static User CreateUser(string email = "user@example.com", string first = "John", string last = "Doe",
        Roles role = Roles.User)
    {
        var hashed = BCrypt.Net.BCrypt.HashPassword("P@ssw0rd!");
        return User.Create(first, last, email, hashed, role);
    }

    [Fact]
    public async Task RegisterNewUser_ReturnsValidationFailure_WhenInputInvalid()
    {
        var service = CreateService();

        var cmd = new UserRegistrationCommand
        {
            Firstname = "",
            Lastname = "",
            Email = "not-an-email",
            Password = ""
        };

        var result = await service.RegisterNewUser(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Validation error", result.Message);

        Assert.NotEmpty(result.ValidationErrors);
    }

    [Fact]
    public async Task RegisterNewUser_Fails_WhenEmailAlreadyExists()
    {
        _userRepoMock.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(true);

        var service = CreateService();

        var cmd = new UserRegistrationCommand
        {
            Firstname = "John",
            Lastname = "Doe",
            Email = "user@example.com",
            Password = "P@ssw0rd!"
        };

        var result = await service.RegisterNewUser(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Account with given email address already exists", result.Message);

        _userRepoMock.Verify(r => r.ExistsByEmailAsync("user@example.com"), Times.Once);

        _userRepoMock.Verify(r => r.InsertUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterNewUser_Succeeds_AndPublishesEmail()
    {
        _userRepoMock.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        _busMock.Setup(b => b.PushToServiceBusQueueAsync(It.IsAny<EmailDetails>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        var cmd = new UserRegistrationCommand
        {
            Firstname = "John",
            Lastname = "Doe",
            Email = "user@example.com",
            Password = "P@ssw0rd!"
        };

        var result = await service.RegisterNewUser(cmd);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Account created successfully", result.Message);

        _userRepoMock.Verify(r => r.InsertUserAsync(It.IsAny<User>()), Times.Once);

        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);

        _busMock.Verify(b => b.PushToServiceBusQueueAsync(
            It.Is<EmailDetails>(e => e.RecipientEmail == "user@example.com" && e.Subject == "REGISTRATION COMPLETE"),
            "email-queue"), Times.Once);
    }

    [Fact]
    public async Task RegisterNewUser_Fails_WhenSaveChangesReturnsFalse()
    {
        _userRepoMock.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync(false);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        var service = CreateService();

        var cmd = new UserRegistrationCommand
        {
            Firstname = "John",
            Lastname = "Doe",
            Email = "user@example.com",
            Password = "P@ssw0rd!"
        };

        var result = await service.RegisterNewUser(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Unable to create new account at the moment.", result.Message);
    }

    [Fact]
    public async Task Login_ReturnsValidationFailure_WhenInputInvalid()
    {
        var service = CreateService();

        var cmd = new UserLoginCommand { Email = "bad", Password = "" };

        var result = await service.Login(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Validation error", result.Message);

        Assert.NotEmpty(result.ValidationErrors);
    }

    [Fact]
    public async Task Login_Fails_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        var service = CreateService();

        var cmd = new UserLoginCommand { Email = "notfound@example.com", Password = "P@ssw0rd!" };

        var result = await service.Login(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Invalid email or password", result.Message);
    }

    [Fact]
    public async Task Login_Fails_WhenPasswordDoesNotMatch()
    {
        var user = CreateUser();

        typeof(User).GetProperty("Password")!.SetValue(user, BCrypt.Net.BCrypt.HashPassword("Different!"));

        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com")).ReturnsAsync(user);

        var service = CreateService();

        var cmd = new UserLoginCommand { Email = "user@example.com", Password = "P@ssw0rd!" };

        var result = await service.Login(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Invalid email or password", result.Message);
    }

    [Fact]
    public async Task Login_Succeeds_AndReturnsTokens()
    {
        var user = CreateUser();

        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com")).ReturnsAsync(user);

        _tokenServiceMock.Setup(t => t.GenerateJwtToken(user)).Returns("jwt-token");

        _tokenServiceMock.Setup(t => t.GenerateRefreshToken()).Returns("refresh-token");

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        var service = CreateService();

        var cmd = new UserLoginCommand { Email = "user@example.com", Password = "P@ssw0rd!" };

        var result = await service.Login(cmd);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Login successful", result.Message);

        Assert.NotNull(result.Value);

        Assert.Equal(user.Id, result.Value!.UserId);

        Assert.Equal("jwt-token", result.Value.JwtToken);

        Assert.Equal("refresh-token", result.Value.RefreshToken);

        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Login_Fails_WhenRefreshTokenNotSaved()
    {
        var user = CreateUser();

        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com")).ReturnsAsync(user);

        _tokenServiceMock.Setup(t => t.GenerateJwtToken(user)).Returns("jwt-token");

        _tokenServiceMock.Setup(t => t.GenerateRefreshToken()).Returns("refresh-token");

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        var service = CreateService();

        var cmd = new UserLoginCommand { Email = "user@example.com", Password = "P@ssw0rd!" };

        var result = await service.Login(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Unable to generate refresh token", result.Message);
    }

    [Fact]
    public async Task ValidateRefreshToken_ReturnsValidationFailure_WhenInputInvalid()
    {
        var service = CreateService();

        var cmd = new RefreshTokenCommand { UserId = Guid.Empty, RefreshToken = "" };

        var result = await service.ValidateRefreshTokenAndGenerateNewJwtToken(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Validation error", result.Message);

        Assert.NotEmpty(result.ValidationErrors);
    }

    [Fact]
    public async Task ValidateRefreshToken_Fails_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

        var service = CreateService();

        var cmd = new RefreshTokenCommand { UserId = Guid.NewGuid(), RefreshToken = "rtok" };

        var result = await service.ValidateRefreshTokenAndGenerateNewJwtToken(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Could not find user with the given identifier", result.Message);
    }

    [Fact]
    public async Task ValidateRefreshToken_Fails_WhenTokenMismatch()
    {
        var user = CreateUser();

        typeof(User).GetProperty("RefreshToken")!.SetValue(user, "expected-token");

        typeof(User).GetProperty("RefreshTokenExpiryTime")!.SetValue(user, DateTime.UtcNow.AddDays(1));

        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var service = CreateService();

        var cmd = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "wrong-token" };

        var result = await service.ValidateRefreshTokenAndGenerateNewJwtToken(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Invalid refresh token provided", result.Message);
    }

    [Fact]
    public async Task ValidateRefreshToken_Fails_WhenTokenExpired()
    {
        var user = CreateUser();

        typeof(User).GetProperty("RefreshToken")!.SetValue(user, "expected-token");

        typeof(User).GetProperty("RefreshTokenExpiryTime")!.SetValue(user, DateTime.UtcNow.AddMinutes(30));

        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var service = CreateService();

        var cmd = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "expected-token" };

        var result = await service.ValidateRefreshTokenAndGenerateNewJwtToken(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Refresh token provided has expired", result.Message);
    }

    [Fact]
    public async Task ValidateRefreshToken_Succeeds_AndReturnsNewTokens()
    {
        var user = CreateUser();

        typeof(User).GetProperty("RefreshToken")!.SetValue(user, "expected-token");

        typeof(User).GetProperty("RefreshTokenExpiryTime")!.SetValue(user, DateTime.UtcNow.AddDays(1));

        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        _tokenServiceMock.Setup(t => t.GenerateJwtToken(user)).Returns("new-jwt");

        _tokenServiceMock.Setup(t => t.GenerateRefreshToken()).Returns("new-refresh");

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        var service = CreateService();

        var cmd = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "expected-token" };

        var result = await service.ValidateRefreshTokenAndGenerateNewJwtToken(cmd);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Jwt token and refresh token was generated successfully", result.Message);

        Assert.NotNull(result.Value);

        Assert.Equal("new-jwt", result.Value!.JwtToken);

        Assert.Equal("new-refresh", result.Value.RefreshToken);
    }

    [Fact]
    public async Task ValidateRefreshToken_Fails_WhenNewRefreshTokenNotSaved()
    {
        var user = CreateUser();

        typeof(User).GetProperty("RefreshToken")!.SetValue(user, "expected-token");

        typeof(User).GetProperty("RefreshTokenExpiryTime")!.SetValue(user, DateTime.UtcNow.AddDays(1));

        _userRepoMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

        _tokenServiceMock.Setup(t => t.GenerateJwtToken(user)).Returns("new-jwt");

        _tokenServiceMock.Setup(t => t.GenerateRefreshToken()).Returns("new-refresh");

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        var service = CreateService();

        var cmd = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "expected-token" };

        var result = await service.ValidateRefreshTokenAndGenerateNewJwtToken(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Unable to generate refresh token", result.Message);
    }
}