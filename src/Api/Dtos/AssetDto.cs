using Domain.Asset;

namespace Api.Dtos;

public record AssetDto(
    Guid Id,
    string Title,
    string Description,
    AssetAttributesDto Attributes)
{
    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];

    public static AssetDto FromDomainModel(Asset asset)
        => new(
            Id: asset.Id.Value,
            Title: asset.Title,
            Description: asset.Description,
            Attributes: AssetAttributesDto.FromDomainModel(asset.Attributes))
        {
            Categories = asset.AssetCategories
                .Where(assetCategory => assetCategory.Category is not null)
                .Select(assetCategory => CategoryDto.FromDomainModel(assetCategory.Category!))
                .ToList()
        };
}

public record CreateAssetDto(
    string Title,
    string Description,
    AssetAttributesDto Attributes,
    IReadOnlyList<Guid> CategoryIds);

public record UpdateAssetDto(
    string Title,
    string Description,
    AssetAttributesDto Attributes,
    IReadOnlyList<Guid> CategoryIds);

public record AssetAttributesDto(
    int? PolygonCount,
    string? FileFormat,
    string? RenderEngine,
    bool? HasTextures)
{
    public static AssetAttributesDto FromDomainModel(AssetAttributes attributes)
        => new(
            attributes.PolygonCount,
            attributes.FileFormat,
            attributes.RenderEngine,
            attributes.HasTextures);

    public static AssetAttributes ToDomainModel(AssetAttributesDto attributes)
        => AssetAttributes.New(
            attributes.PolygonCount,
            attributes.FileFormat,
            attributes.RenderEngine,
            attributes.HasTextures);
}