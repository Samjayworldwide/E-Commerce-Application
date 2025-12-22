using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Application.Validators;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;
using Microsoft.Extensions.Options;
using SharedKernel.Extensions;


namespace E_CommerceApplication.Application.Implementations;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class AuthenticationService(
    IOptions<ServiceBusSettings> serviceBusOptions,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IServiceBusPublisher serviceBusPublisher,
    ITokenGeneratorService tokenGeneratorService) : IAuthenticationService
{
    private readonly ServiceBusSettings _serviceBusSettings =
        serviceBusOptions.Value ?? throw new ArgumentNullException(nameof(serviceBusOptions));

    public async Task<Result<string>> RegisterNewUser(UserRegistrationCommand userRegistrationCommand)
    {
        var validationResult = await new UserRegistrationCommandValidator().ValidateAsync(userRegistrationCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();

            return Result<string>.ValidationFailure("Validation error", validationErrors);
        }

        var existsByEmail = await userRepository.ExistsByEmailAsync(userRegistrationCommand.Email);

        if (existsByEmail)
            return Result<string>.Failure("Account with given email address already exists");

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(userRegistrationCommand.Password);

        var user = User.Create(userRegistrationCommand.Firstname, userRegistrationCommand.Lastname,
            userRegistrationCommand.Email, hashedPassword, Roles.User);

        await userRepository.InsertUserAsync(user);

        var isSaved = await unitOfWork.SaveChangesAsync();

        var mailBody = AppExtensions.RegistrationCompleteMailBody(userRegistrationCommand.Firstname);

        var emailDetails = new EmailDetails
        {
            RecipientEmail = userRegistrationCommand.Email,
            Body = mailBody,
            Subject = "REGISTRATION COMPLETE"
        };

        await serviceBusPublisher.PushToServiceBusQueueAsync(emailDetails, _serviceBusSettings.EmailQueueName);

        return isSaved
            ? Result<string>.Success("Account created successfully")
            : Result<string>.Failure("Unable to create new account at the moment.");
    }

    public async Task<Result<LoginResponse>> Login(UserLoginCommand userLoginCommand)
    {
        var validationResult = await new UserLoginCommandValidator().ValidateAsync(userLoginCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();

            return Result<LoginResponse>.ValidationFailure("Validation error", validationErrors);
        }

        var user = await userRepository.GetByEmailAsync(userLoginCommand.Email);

        if (user is null)
            return Result<LoginResponse>.Failure("Invalid email or password");

        var passwordMatches = BCrypt.Net.BCrypt.Verify(userLoginCommand.Password, user.Password);

        if (!passwordMatches)
            return Result<LoginResponse>.Failure("Invalid email or password");

        var jwtToken = tokenGeneratorService.GenerateJwtToken(user);

        var refreshToken = await GenerateAndSaveRefreshToken(user);

        if (string.IsNullOrEmpty(refreshToken))
            return Result<LoginResponse>.Failure("Unable to generate refresh token");

        var loginResponse = new LoginResponse
        {
            UserId = user.Id,
            Firstname = user.FirstName,
            JwtToken = jwtToken,
            RefreshToken = refreshToken
        };

        return Result<LoginResponse>.Success(loginResponse, "Login successful");
    }

    public async Task<Result<LoginResponse>> ValidateRefreshTokenAndGenerateNewJwtToken(
        RefreshTokenCommand refreshTokenCommand)
    {
        var validationResult = await new RefreshTokenCommandValidator().ValidateAsync(refreshTokenCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();

            return Result<LoginResponse>.ValidationFailure("Validation error", validationErrors);
        }

        var user = await userRepository.GetByIdAsync(refreshTokenCommand.UserId);

        if (user is null)
            return Result<LoginResponse>.Failure("Could not find user with the given identifier");

        if (!user.RefreshToken!.Equals(refreshTokenCommand.RefreshToken))
            return Result<LoginResponse>.Failure("Invalid refresh token provided");

        if (user.RefreshTokenExpiryTime <= DateTime.UtcNow.AddHours(1))
            return Result<LoginResponse>.Failure("Refresh token provided has expired");

        var jwtToken = tokenGeneratorService.GenerateJwtToken(user);

        var refreshToken = await GenerateAndSaveRefreshToken(user);

        if (string.IsNullOrEmpty(refreshToken))
            return Result<LoginResponse>.Failure("Unable to generate refresh token");

        var loginResponse = new LoginResponse
        {
            UserId = user.Id,
            Firstname = user.FirstName,
            JwtToken = jwtToken,
            RefreshToken = refreshToken
        };

        return Result<LoginResponse>.Success(loginResponse, "Jwt token and refresh token was generated successfully");
    }

    private async Task<string?> GenerateAndSaveRefreshToken(User user)
    {
        var refreshToken = tokenGeneratorService.GenerateRefreshToken();

        var refreshTokenExpiryTime = DateTime.UtcNow.AddDays(1);

        user.CreateRefreshToken(refreshToken, refreshTokenExpiryTime);

        var isUpdated = await unitOfWork.SaveChangesAsync();

        return !isUpdated ? null : refreshToken;
    }
}