using Domain.Category;

namespace Domain.Asset;

public class Asset
{
    public AssetId Id  { get; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime CreatedAt { get; }

    public AssetAttributes Attributes { get; private set; }
    
    public ICollection<PreviewImage> PreviewImages { get; private set; } = [];
    
    public ICollection<AssetCategory> AssetCategories { get; } = [];

    private Asset(AssetId id, string title, string description, DateTime createdAt)
        => (Id, Title, Description, CreatedAt) = (id, title, description, createdAt);

    public static Asset New(
        AssetId id,
        string title,
        string description,
        AssetAttributes attributes,
        IEnumerable<CategoryId> categoryIds)
    {
        var asset = new Asset(id, title, description, DateTime.UtcNow)
        {
            Attributes = attributes
        };

        foreach (var categoryId in categoryIds)
        {
            asset.AssetCategories.Add(
                AssetCategory.New(id, categoryId));
        }

        return asset;
    }

    public void Update(string title, string description)
    {
        Title = title;
        Description = description;
        UpdatedAt = DateTime.UtcNow;
    }
}