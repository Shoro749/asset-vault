using Domain.Asset;
using Domain.Category;

namespace Tests.Data.Assets;

public static class AssetTestData
{
    public static AssetAttributes TestAttributes() => AssetAttributes.New(1200, "fbx", "Cycles", true);

    public static Asset FirstTestAsset() => AssetWithAttributes(TestAttributes(), "First test asset");

    public static Asset SecondTestAsset() => AssetWithAttributes(TestAttributes(), "Second test asset");

    public static Asset AssetWithAttributes(AssetAttributes attributes, string title = "Asset with attributes")
        => Asset.New(AssetId.New(), title, $"{title} description", attributes);

    public static Asset AssetWithCategories(IEnumerable<Category> categories, string title = "Asset with categories")
    {
        var asset = AssetWithAttributes(TestAttributes(), title);

        foreach (var category in categories)
        {
            asset.AddCategory(category.Id);
        }

        return asset;
    }

    public static PreviewImage PreviewImageFor(Asset asset, string originalName = "preview.png") => PreviewImage.New(PreviewImageId.New(), originalName, asset.Id);
}