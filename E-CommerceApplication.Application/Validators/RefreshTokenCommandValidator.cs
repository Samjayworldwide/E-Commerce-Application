using E_CommerceApplication.Application.Commands;
using FluentValidation;

namespace E_CommerceApplication.Application.Validators;

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotNull()
            .WithMessage("User id  is required");
        
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .NotNull()
            .WithMessage("Refresh token is required");
    }
}