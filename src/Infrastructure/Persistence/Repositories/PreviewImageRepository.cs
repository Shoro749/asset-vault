using Application.Common.Interfaces;
using Domain.Asset;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PreviewImageRepository(ApplicationDbContext context)
    : IPreviewImageRepository
{
    public async Task<Option<PreviewImage>> GetById(
        AssetId assetId,
        PreviewImageId imageId,
        CancellationToken cancellationToken)
    {
        var image = await context.PreviewImages
            .AsNoTracking()
            .FirstOrDefaultAsync(
                pi => pi.AssetId == assetId && pi.Id == imageId,
                cancellationToken);

        return image ?? Option<PreviewImage>.None;
    }

    public async Task<PreviewImage> Add(PreviewImage image, CancellationToken cancellationToken)
    {
        await context.PreviewImages.AddAsync(image, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return image;
    }

    public async Task Delete(PreviewImage image, CancellationToken cancellationToken)
    {
        context.PreviewImages.Remove(image);
        await context.SaveChangesAsync(cancellationToken);
    }
}