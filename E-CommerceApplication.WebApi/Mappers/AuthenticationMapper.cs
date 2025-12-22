using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.WebApi.Dtos.Request;

namespace E_CommerceApplication.WebApi.Mappers;

public static class AuthenticationMapper
{
    public static UserRegistrationCommand MapToUserRegistrationCommand(this UserRegistrationDto userRegistrationDto)
    {
        return new UserRegistrationCommand
        {
            Firstname = userRegistrationDto.FirstName,
            Lastname = userRegistrationDto.LastName,
            Email = userRegistrationDto.Email,
            Password = userRegistrationDto.Password,
        };
    }

    public static UserLoginCommand MapToUserLoginCommand(this UserLoginDto userLoginDto)
    {
        return new UserLoginCommand
        {
            Email = userLoginDto.Email,
            Password = userLoginDto.Password,
        };
    }

    public static RefreshTokenCommand MapToRefreshTokenCommand(this RefreshTokenDto refreshTokenDto)
    {
        return new RefreshTokenCommand
        {
            UserId = refreshTokenDto.UserId,
            RefreshToken = refreshTokenDto.RefreshToken,
        };
    }
}