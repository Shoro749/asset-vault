using System.Net;
using System.Net.Http.Headers;
using Domain.Asset;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Assets;
using Xunit;

namespace Api.Tests.Integration.Assets;

public class AssetImageControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly IntegrationTestWebFactory _factory;
    private readonly Asset _asset = AssetTestData.FirstTestAsset();
    private readonly Asset _otherAsset = AssetTestData.SecondTestAsset();

    public AssetImageControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ShouldUploadImage()
    {
        const string fileName = "uploaded-preview.png";
        var imageBytes = TestImageBytes();
        using var multipartContent = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(imageBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        multipartContent.Add(fileContent, "imageFile", fileName);

        var response = await Client.PostAsync($"assets/{_asset.Id.Value}/images", multipartContent);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var image = await Context.PreviewImages
            .AsNoTracking()
            .SingleAsync(previewImage => previewImage.AssetId == _asset.Id);
        image.OriginalName.Should().Be(fileName);
        image.AssetId.Should().Be(_asset.Id);

        var savedFilePath = Path.Combine(_factory.FileStorageRootPath, image.FilePath);
        File.Exists(savedFilePath).Should().BeTrue();
        (await File.ReadAllBytesAsync(savedFilePath)).Should().Equal(imageBytes);
    }

    [Fact]
    public async Task ShouldNotUploadImageBecauseAssetNotExists()
    {
        var missingAssetId = AssetId.New();
        using var multipartContent = CreateMultipartContent("missing-asset.png", TestImageBytes());

        var response = await Client.PostAsync(
            $"assets/{missingAssetId.Value}/images",
            multipartContent);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Context.PreviewImages.AnyAsync(image => image.AssetId == missingAssetId)).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldGetImage()
    {
        var image = AssetTestData.PreviewImageFor(_asset, "test-image.png");
        var imageBytes = TestImageBytes();
        Context.PreviewImages.Add(image);
        await Context.SaveChangesAsync();
        var savedFilePath = Path.Combine(_factory.FileStorageRootPath, image.FilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(savedFilePath)!);
        await File.WriteAllBytesAsync(savedFilePath, imageBytes);

        var response = await Client.GetAsync(
            $"assets/{_asset.Id.Value}/images/{image.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(imageBytes);
    }

    [Fact]
    public async Task ShouldNotGetImageBecauseNotExists()
    {
        var response = await Client.GetAsync(
            $"assets/{_asset.Id.Value}/images/{PreviewImageId.New().Value}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetImageBecauseFileNotExists()
    {
        var image = AssetTestData.PreviewImageFor(_asset);
        Context.PreviewImages.Add(image);
        await Context.SaveChangesAsync();

        var response = await Client.GetAsync(
            $"assets/{_asset.Id.Value}/images/{image.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotGetImageBecauseBelongsToAnotherAsset()
    {
        var image = AssetTestData.PreviewImageFor(_asset);
        Context.PreviewImages.Add(image);
        await Context.SaveChangesAsync();

        var response = await Client.GetAsync(
            $"assets/{_otherAsset.Id.Value}/images/{image.Id.Value}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public async Task InitializeAsync()
    {
        await Context.Assets.AddRangeAsync(_asset, _otherAsset);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();
        await Context.Assets
            .Where(asset => asset.Id == _asset.Id || asset.Id == _otherAsset.Id)
            .ExecuteDeleteAsync();

        foreach (var asset in new[] { _asset, _otherAsset })
        {
            var assetDirectory = Path.Combine(_factory.FileStorageRootPath, asset.Id.Value.ToString());
            if (Directory.Exists(assetDirectory))
            {
                Directory.Delete(assetDirectory, recursive: true);
            }
        }

        Context.ChangeTracker.Clear();
    }

    private static MultipartFormDataContent CreateMultipartContent(string fileName, byte[] imageBytes)
    {
        var multipartContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(imageBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        multipartContent.Add(fileContent, "imageFile", fileName);

        return multipartContent;
    }

    private static byte[] TestImageBytes() => [137, 80, 78, 71, 13, 10, 26, 10, 1, 2, 3];
}