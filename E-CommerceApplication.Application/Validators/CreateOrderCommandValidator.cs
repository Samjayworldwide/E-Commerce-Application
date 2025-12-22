using E_CommerceApplication.Application.Commands;
using FluentValidation;

namespace E_CommerceApplication.Application.Validators;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.TotalAmount)
            .GreaterThan(0)
            .WithMessage("Total amount must be greater than zero");

        RuleFor(x => x.CustomerPhoneNumber)
            .NotNull()
            .NotEmpty()
            .WithMessage("Customer phone number is required")
            .Length(11)
            .WithMessage("Customer phone number must be exactly 11 characters")
            .Matches(@"^\d+$")
            .WithMessage("Customer phone number must contain only digits");

        RuleFor(x => x.ShippingCountry)
            .NotNull()
            .NotEmpty()
            .WithMessage("Shipping country is required");

        RuleFor(x => x.ShippingState)
            .NotNull()
            .NotEmpty()
            .WithMessage("Shipping state is required");
        
        RuleFor(x => x.ShippingCity)
            .NotNull()
            .NotEmpty()
            .WithMessage("Shipping city is required");

        RuleFor(x => x.ShippingAddress)
            .NotNull()
            .NotEmpty()
            .WithMessage("Shipping address is required");
    }
}