using FluentValidation;

namespace Application.Assets.Commands;

public class DeleteAssetCommandValidator : AbstractValidator<DeleteAssetCommand>
{
    public DeleteAssetCommandValidator()
    {
        RuleFor(a => a.AssetId).NotEmpty();
    }
}