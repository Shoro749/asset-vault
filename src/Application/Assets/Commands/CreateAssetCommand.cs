using Application.Assets.Exceptions;
using Application.Common.Interfaces;
using Domain.Asset;
using Domain.Category;
using LanguageExt;
using MediatR;

namespace Application.Assets.Commands;

public record CreateAssetCommand : IRequest<Either<AssetException, Asset>>
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required AssetAttributes Attributes { get; init; }
    public required List<Guid> CategoryIds { get; init; }
}

public class CreateAssetCommandHandler(IAssetRepository assetRepository, ICategoryRepository categoryRepository)
    : IRequestHandler<CreateAssetCommand, Either<AssetException, Asset>>
{
    public async Task<Either<AssetException, Asset>> Handle(
        CreateAssetCommand request, 
        CancellationToken cancellationToken)
    {
        var existingAsset = await assetRepository.GetByTitle(request.Title.Trim(), cancellationToken);
        return await existingAsset.MatchAsync(
            a => new AssetAlreadyExistsException(a.Id),
            () => CheckCategoryIds(request, cancellationToken)
                .BindAsync(categoryIds => CreateEntity(request, categoryIds, cancellationToken)));
    }

    private async Task<Either<AssetException, Asset>> CreateEntity(
        CreateAssetCommand request, 
        IReadOnlyList<CategoryId> categoryIds,
        CancellationToken cancellationToken)
    {
        try
        {
            var asset = Asset.New(AssetId.New(), request.Title, request.Description, request.Attributes);

            foreach (var categoryId in categoryIds) asset.AddCategory(categoryId);
            
            return await assetRepository.Add(asset, cancellationToken);
        }
        catch (Exception ex)
        {
            return new AssetUnhandledException(AssetId.Empty(), ex);
        }
    }

    private async Task<Either<AssetException, IReadOnlyList<CategoryId>>> CheckCategoryIds(
        CreateAssetCommand request,
        CancellationToken cancellationToken)
    {
        var categoryIds = request.CategoryIds
            .Distinct()
            .Select(id => new CategoryId(id))
            .ToList();

        if (categoryIds.Count == 0) return categoryIds;

        try
        {
            var categories = await categoryRepository.GetByIds(categoryIds, cancellationToken);
            var existingCategoryIds = categories
                .Select(category => category.Id)
                .ToHashSet();

            var missingCategoryId = categoryIds.FirstOrDefault(id => !existingCategoryIds.Contains(id));

            return missingCategoryId is null ? categoryIds : new AssetCategoryNotFoundException(missingCategoryId);
        }
        catch (Exception ex)
        {
            return new AssetUnhandledException(AssetId.Empty(), ex);
        }
    }
}