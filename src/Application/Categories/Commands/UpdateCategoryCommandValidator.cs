using FluentValidation;

namespace Application.Categories.Commands;

public class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(category => category.CategoryId).NotEmpty();
        RuleFor(category => category.Name).NotEmpty().MaximumLength(255);
    }
}