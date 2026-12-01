using Domain.Category;

namespace Tests.Data.Categories;

public static class CategoriesTestData
{
    public static Category FirstTestCategory() => Category.New(CategoryId.New(), "First test category");
    public static Category SecondTestCategory() => Category.New(CategoryId.New(), "Second test category");
    public static Category ThirdTestCategory() => Category.New(CategoryId.New(), "Third test category");
    public static Category FourthTestCategory() => Category.New(CategoryId.New(), "Forth test category");
    public static Category FifthTestCategory() => Category.New(CategoryId.New(), "Fifth test category");
}