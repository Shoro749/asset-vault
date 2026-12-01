using Application.Categories.Exceptions;
using Application.Common.Interfaces;
using Domain.Category;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Categories.Commands;

public record UpdateCategoryCommand : IRequest<Either<CategoryException, Category>>
{
    public required Guid CategoryId { get; init; }
    public required string Name { get; init; }
}

public class UpdateCategoryCommandHandler(ICategoryRepository repository)
    : IRequestHandler<UpdateCategoryCommand, Either<CategoryException, Category>>
{
    public async Task<Either<CategoryException, Category>> Handle(
        UpdateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var categoryId = new CategoryId(request.CategoryId);

        try
        {
            var category = await repository.GetById(categoryId, cancellationToken);

            return await category.MatchAsync(
                existing => CheckDuplicates(existing.Id, request.Name.Trim(), cancellationToken)
                    .BindAsync(_ => UpdateEntity(existing, request.Name.Trim(), cancellationToken)),
                () => new CategoryNotFoundException(categoryId));
        }
        catch (Exception ex)
        {
            return new CategoryUnhandledException(categoryId, ex);
        }
    }

    private async Task<Either<CategoryException, Unit>> CheckDuplicates(
        CategoryId categoryId,
        string name,
        CancellationToken cancellationToken)
    {
        var category = await repository.GetByName(name, cancellationToken);

        return category.Match<Either<CategoryException, Unit>>(
            existing => existing.Id == categoryId ? Unit.Default : new CategoryAlreadyExistsException(existing.Id),
            () => Unit.Default);
    }

    private async Task<Either<CategoryException, Category>> UpdateEntity(
        Category category,
        string name,
        CancellationToken cancellationToken)
    {
        try
        {
            category.UpdateName(name);
            return await repository.Update(category, cancellationToken);
        }
        catch (Exception ex)
        {
            return new CategoryUnhandledException(category.Id, ex);
        }
    }
}