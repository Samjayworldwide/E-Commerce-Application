using E_CommerceApplication.Application.Commands;
using FluentValidation;

namespace E_CommerceApplication.Application.Validators;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    private static readonly string[] AllowedMimeTypes =
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private const long MaxFileSize = 5 * 1024 * 1024;

    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .NotNull()
            .WithMessage("Name is required")
            .MinimumLength(3)
            .WithMessage("product Name must be at least 3 characters long");

        RuleFor(x => x.Description)
            .NotEmpty()
            .NotNull()
            .WithMessage("Description is required")
            .MinimumLength(3)
            .WithMessage("product Description must be at least 3 characters long");

        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("Price must be greater than 0");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Quantity must be greater than 0");

        RuleFor(x => x.Category).Must(Enum.IsDefined)
            .WithMessage("Category must be a valid category");

        RuleFor(x => x.Image)
            .NotNull()
            .WithMessage("Please provide an image")
            .Must(file => file.Length > 0)
            .WithMessage("Image file is empty")
            .Must(file => file.Length <= MaxFileSize)
            .WithMessage("Image size must not exceed 5MB")
            .Must(file => AllowedMimeTypes.Contains(file.ContentType))
            .WithMessage("Only JPG, PNG or WEBP images are allowed");
    }
}