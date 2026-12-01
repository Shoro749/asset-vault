using Domain.Category;

namespace Domain.Asset;

public class Asset
{
    public AssetId Id { get; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime CreatedAt { get; }

    public AssetAttributes Attributes { get; private set; }

    public ICollection<PreviewImage> PreviewImages { get; private set; } = [];

    public ICollection<AssetCategory> AssetCategories { get; } = [];

    private Asset(AssetId id, string title, string description, DateTime createdAt)
        => (Id, Title, Description, CreatedAt) = (id, title, description, createdAt);

    public static Asset New(AssetId id, string title, string description, AssetAttributes attributes)
        => new(id, title, description, DateTime.UtcNow) { Attributes = attributes };

    public void Update(string title, string description, AssetAttributes attributes)
    {
        Title = title;
        Description = description;
        Attributes = attributes;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddCategory(CategoryId categoryId)
    {
        if (AssetCategories.Any(ac => ac.CategoryId == categoryId)) return;

        AssetCategories.Add(AssetCategory.New(Id, categoryId));
    }

    public void RemoveCategory(CategoryId categoryId)
    {
        var assetCategory = AssetCategories.FirstOrDefault(ac => ac.CategoryId == categoryId);

        if (assetCategory is not null) AssetCategories.Remove(assetCategory);
    }

    public void SetCategories(IEnumerable<CategoryId> categoryIds)
    {
        var newCategoryIds = categoryIds.ToHashSet();

        var categoriesToRemove = AssetCategories
            .Where(ac => !newCategoryIds.Contains(ac.CategoryId))
            .ToList();

        foreach (var category in categoriesToRemove) AssetCategories.Remove(category);

        var existingCategoryIds = AssetCategories
            .Select(ac => ac.CategoryId)
            .ToHashSet();

        foreach (var categoryId in newCategoryIds)
        {
            if (!existingCategoryIds.Contains(categoryId))
                AddCategory(categoryId);
        }
    }
}