using E_CommerceApplication.Application.Commands;
using FluentValidation;

namespace E_CommerceApplication.Application.Validators;

public class AddToCartCommandValidator : AbstractValidator<AddToCartCommand>
{
    public AddToCartCommandValidator()
    {
        RuleFor(x => x.ProductId)
            .NotNull()
            .WithMessage("Product Id is required");
        
        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Quantity must be greater than 0");
    }
}