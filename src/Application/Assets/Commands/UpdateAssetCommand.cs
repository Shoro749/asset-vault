using Application.Assets.Exceptions;
using Application.Common.Interfaces;
using Domain.Asset;
using Domain.Category;
using LanguageExt;
using Unit = LanguageExt.Unit;
using MediatR;

namespace Application.Assets.Commands;

public record UpdateAssetCommand : IRequest<Either<AssetException, Asset>>
{
    public required Guid AssetId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required AssetAttributes Attributes { get; init; }
    public required List<Guid> CategoryIds { get; init; }
}

public class UpdateAssetCommandHandler(IAssetRepository assetRepository, ICategoryRepository categoryRepository)
    : IRequestHandler<UpdateAssetCommand, Either<AssetException, Asset>>
{
    public async Task<Either<AssetException, Asset>> Handle(
        UpdateAssetCommand request,
        CancellationToken cancellationToken)
    {
        var assetId = new AssetId(request.AssetId);

        var asset = await assetRepository.GetById(assetId, cancellationToken);
        return await asset.MatchAsync(
            a => CheckDuplicates(a.Id, request.Title.Trim(), cancellationToken)
                .BindAsync(_ => CheckCategoryIds(request.CategoryIds, cancellationToken))
                .BindAsync(categoryIds => UpdateEntity(a, request, categoryIds, cancellationToken)),
            () => new AssetNotFoundException(assetId));
    }

    private async Task<Either<AssetException, Asset>> UpdateEntity(
        Asset asset,
        UpdateAssetCommand request,
        IReadOnlyList<CategoryId> categoryIds,
        CancellationToken cancellationToken)
    {
        try
        {
            asset.Update(request.Title, request.Description, request.Attributes);
            asset.SetCategories(categoryIds);

            return await assetRepository.Update(asset, cancellationToken);
        }
        catch (Exception ex)
        {
            return new AssetUnhandledException(asset.Id, ex);
        }
    }

    private async Task<Either<AssetException, IReadOnlyList<CategoryId>>> CheckCategoryIds(
        IReadOnlyList<Guid> requestedCategoryIds,
        CancellationToken cancellationToken)
    {
        var categoryIds = requestedCategoryIds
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

            return missingCategoryId is null
                ? categoryIds
                : new AssetCategoryNotFoundException(missingCategoryId);
        }
        catch (Exception ex)
        {
            return new AssetUnhandledException(AssetId.Empty(), ex);
        }
    }

    private async Task<Either<AssetException, Unit>> CheckDuplicates(
        AssetId aId,
        string title,
        CancellationToken cancellationToken)
    {
        var asset = await assetRepository.GetByTitle(title, cancellationToken);

        return asset.Match<Either<AssetException, Unit>>(
            a => a.Id == aId ? Unit.Default : new AssetAlreadyExistsException(a.Id),
            () => Unit.Default);
    }
}