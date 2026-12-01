using FluentValidation;

namespace Application.Categories.Commands;

public class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryCommandValidator()
    {
        RuleFor(category => category.CategoryId).NotEmpty();
    }
}