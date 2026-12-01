using Domain.Asset;
using LanguageExt;

namespace Application.Common.Interfaces;

public interface IPreviewImageRepository
{
    Task<Option<PreviewImage>> GetById(
        AssetId assetId,
        PreviewImageId imageId,
        CancellationToken cancellationToken = default);

    Task<PreviewImage> Add(PreviewImage image, CancellationToken cancellationToken = default);
    Task Delete(PreviewImage image, CancellationToken cancellationToken = default);
}