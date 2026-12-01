using Domain.Asset;

namespace Api.Dtos;

public record AssetDto(
    Guid Id,
    string Title,
    string Description,
    AssetAttributesDto Attributes)
{
    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
    public IReadOnlyList<PreviewImageDto> PreviewImages { get; init; } = [];

    public static AssetDto FromDomainModel(Asset asset)
        => new(
            Id: asset.Id.Value,
            Title: asset.Title,
            Description: asset.Description,
            Attributes: AssetAttributesDto.FromDomainModel(asset.Attributes))
        {
            Categories = asset.AssetCategories
                .Where(ac => ac.Category is not null)
                .Select(ac => CategoryDto.FromDomainModel(ac.Category!))
                .ToList(),

            PreviewImages = asset.PreviewImages
                .Select(PreviewImageDto.FromDomainModel)
                .ToList()
        };
}

public record PreviewImageDto(
    Guid Id,
    string OriginalName,
    string Url)
{
    public static PreviewImageDto FromDomainModel(PreviewImage image)
        => new(
            image.Id.Value,
            image.OriginalName,
            $"/assets/{image.AssetId.Value}/images/{image.Id.Value}");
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