using Application.Categories.Exceptions;
using Application.Common.Interfaces;
using Domain.Category;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Categories.Commands;

public record DeleteCategoryCommand : IRequest<Either<CategoryException, Unit>>
{
    public required Guid CategoryId { get; init; }
}

public class DeleteCategoryCommandHandler(ICategoryRepository repository)
    : IRequestHandler<DeleteCategoryCommand, Either<CategoryException, Unit>>
{
    public async Task<Either<CategoryException, Unit>> Handle(
        DeleteCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var categoryId = new CategoryId(request.CategoryId);

        try
        {
            var category = await repository.GetById(categoryId, cancellationToken);

            return await category.MatchAsync(
                async existing => await DeleteEntity(existing, cancellationToken),
                () => new CategoryNotFoundException(categoryId));
        }
        catch (Exception ex)
        {
            return new CategoryUnhandledException(categoryId, ex);
        }
    }

    private async Task<Either<CategoryException, Unit>> DeleteEntity(
        Category category,
        CancellationToken cancellationToken)
    {
        try
        {
            if (await repository.HasAssets(category.Id, cancellationToken))
            {
                return new CategoryInUseException(category.Id);
            }

            await repository.Delete(category, cancellationToken);
            return Unit.Default;
        }
        catch (Exception ex)
        {
            return new CategoryUnhandledException(category.Id, ex);
        }
    }
}