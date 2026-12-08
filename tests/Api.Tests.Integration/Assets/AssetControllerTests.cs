using System.Net;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Asset;
using Domain.Category;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Assets;
using Tests.Data.Categories;
using Xunit;

namespace Api.Tests.Integration.Assets;

public class AssetControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Category _firstCategory = CategoriesTestData.FirstTestCategory();
    private readonly Category _secondCategory = CategoriesTestData.SecondTestCategory();
    private readonly Category _thirdCategory = CategoriesTestData.ThirdTestCategory();
    
    private readonly Asset _firstAsset;
    private readonly Asset _secondAsset;
    
    private const string AssetsRoute = "assets";

    public AssetControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _firstAsset = AssetTestData.AssetWithCategories([_firstCategory, _secondCategory],"First test asset");
        _secondAsset = AssetTestData.AssetWithCategories([_secondCategory],"Second test asset");
    }

    [Fact]
    public async Task ShouldGetAssets()
    {
        // Arrange

        // Act
        var response = await Client.GetAsync(AssetsRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var responseDto = await response.Content.ReadFromJsonAsync<List<AssetDto>>();

        responseDto.Should().NotBeNull();
        responseDto.Should().HaveCount(2);

        var firstAssetDto = responseDto.Single(asset => asset.Id == _firstAsset.Id.Value);
        firstAssetDto.Title.Should().Be(_firstAsset.Title);
        firstAssetDto.Description.Should().Be(_firstAsset.Description);
        firstAssetDto.Attributes.Should().BeEquivalentTo(AssetAttributesDto.FromDomainModel(_firstAsset.Attributes));
        firstAssetDto.Categories.Select(category => (category.Id, category.Name)).Should().BeEquivalentTo(new[] 
        {
            (_firstCategory.Id.Value, _firstCategory.Name),
            (_secondCategory.Id.Value, _secondCategory.Name)
        });

        var secondAssetDto = responseDto.Single(asset => asset.Id == _secondAsset.Id.Value);
        secondAssetDto.Title.Should().Be(_secondAsset.Title);
        secondAssetDto.Description.Should().Be(_secondAsset.Description);
        secondAssetDto.Attributes.Should().BeEquivalentTo(AssetAttributesDto.FromDomainModel(_secondAsset.Attributes));
        secondAssetDto.Categories.Select(category => (category.Id, category.Name)).Should().BeEquivalentTo(new[] { (_secondCategory.Id.Value, _secondCategory.Name) });
    }

    [Fact]
    public async Task ShouldCreateAsset()
    {
        // Arrange
        var attributes = AssetAttributes.New(2400, "obj", "Eevee", false);
        var request = new CreateAssetDto(
            "Created test asset",
            "Created test asset description",
            AssetAttributesDto.FromDomainModel(attributes),
            [_firstCategory.Id.Value, _thirdCategory.Id.Value]);

        // Act
        var response = await Client.PostAsJsonAsync(AssetsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var responseDto = await response.Content.ReadFromJsonAsync<AssetDto>();
        responseDto.Should().NotBeNull();
        responseDto.Id.Should().NotBeEmpty();

        var assetId = new AssetId(responseDto.Id);
        var dbAsset = await Context.Assets.AsNoTracking().SingleAsync(asset => asset.Id == assetId);
        dbAsset.Title.Should().Be(request.Title);
        dbAsset.Description.Should().Be(request.Description);
        dbAsset.Attributes.Should().BeEquivalentTo(attributes);

        var categoryIds = await Context.AssetCategories
            .AsNoTracking()
            .Where(assetCategory => assetCategory.AssetId == assetId)
            .Select(assetCategory => assetCategory.CategoryId.Value)
            .ToListAsync();
        categoryIds.Should().BeEquivalentTo(request.CategoryIds);
    }

    [Fact]
    public async Task ShouldNotCreateAssetBecauseCategoryNotExists()
    {
        // Arrange
        var request = CreateRequest("Unknown category asset", [Guid.NewGuid()]);

        // Act
        var response = await Client.PostAsJsonAsync(AssetsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotCreateAssetBecauseTitleAlreadyExists()
    {
        // Arrange
        var request = CreateRequest(_firstAsset.Title);

        // Act
        var response = await Client.PostAsJsonAsync(AssetsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ShouldNotCreateAssetBecauseNotValid()
    {
        // Arrange
        var request = CreateRequest("", []);

        // Act
        var response = await Client.PostAsJsonAsync(AssetsRoute, request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldUpdateAsset()
    {
        // Arrange
        var attributes = AssetAttributes.New(3600, "gltf", "Cycles", true);
        var request = new UpdateAssetDto(
            "Updated test asset",
            "Updated test asset description",
            AssetAttributesDto.FromDomainModel(attributes),
            [_secondCategory.Id.Value, _thirdCategory.Id.Value]);

        // Act
        var response = await Client.PutAsJsonAsync($"{AssetsRoute}/{_firstAsset.Id.Value}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        Context.ChangeTracker.Clear();
        var dbAsset = await Context.Assets.AsNoTracking().SingleAsync(asset => asset.Id == _firstAsset.Id);
        dbAsset.Title.Should().Be(request.Title);
        dbAsset.Description.Should().Be(request.Description);
        dbAsset.Attributes.Should().BeEquivalentTo(attributes);

        var categoryIds = await Context.AssetCategories
            .AsNoTracking()
            .Where(assetCategory => assetCategory.AssetId == _firstAsset.Id)
            .Select(assetCategory => assetCategory.CategoryId.Value)
            .ToListAsync();
        categoryIds.Should().BeEquivalentTo(request.CategoryIds);
        categoryIds.Should().NotContain(_firstCategory.Id.Value);
    }

    [Fact]
    public async Task ShouldNotUpdateAssetBecauseCategoryNotExists()
    {
        // Arrange
        var request = UpdateRequest("Updated test asset", [Guid.NewGuid()]);

        // Act
        var response = await Client.PutAsJsonAsync($"{AssetsRoute}/{_firstAsset.Id.Value}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUpdateAssetBecauseNotExists()
    {
        // Arrange
        var request = UpdateRequest("Missing test asset", [_firstCategory.Id.Value]);

        // Act
        var response = await Client.PutAsJsonAsync($"{AssetsRoute}/{Guid.NewGuid()}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldDeleteAsset()
    {
        // Arrange
        var previewImage = AssetTestData.PreviewImageFor(_firstAsset);
        Context.PreviewImages.Add(previewImage);
        await Context.SaveChangesAsync();

        // Act
        var response = await Client.DeleteAsync($"{AssetsRoute}/{_firstAsset.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        Context.ChangeTracker.Clear();
        (await Context.Assets.AnyAsync(asset => asset.Id == _firstAsset.Id)).Should().BeFalse();
        (await Context.AssetCategories.AnyAsync(assetCategory => assetCategory.AssetId == _firstAsset.Id))
            .Should().BeFalse();
        (await Context.PreviewImages.AnyAsync(image => image.Id == previewImage.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task ShouldNotDeleteAssetBecauseNotExists()
    {
        // Arrange

        // Act
        var response = await Client.DeleteAsync($"{AssetsRoute}/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public async Task InitializeAsync()
    {
        await Context.Categories.AddRangeAsync(_firstCategory, _secondCategory, _thirdCategory);

        await Context.Assets.AddRangeAsync(_firstAsset, _secondAsset);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();
        await Context.Assets.ExecuteDeleteAsync();
        await Context.Categories.ExecuteDeleteAsync();
        Context.ChangeTracker.Clear();
    }

    private CreateAssetDto CreateRequest(string title, IReadOnlyList<Guid>? categoryIds = null)
        => new(
            title,
            "Test asset description",
            AssetAttributesDto.FromDomainModel(AssetTestData.TestAttributes()),
            categoryIds ?? []);

    private UpdateAssetDto UpdateRequest(string title, IReadOnlyList<Guid> categoryIds)
        => new(
            title,
            "Updated test asset description",
            AssetAttributesDto.FromDomainModel(AssetTestData.TestAttributes()),
            categoryIds);
}