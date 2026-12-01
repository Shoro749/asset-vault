using Application.Common.Interfaces;
using Application.Common.Interfaces.Queries;
using Domain.Category;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class CategoryRepository(ApplicationDbContext context) : ICategoryRepository, ICategoryQueries
{
    public async Task<IReadOnlyList<Category>> GetAll(CancellationToken cancellationToken)
        => await context.Categories.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<Option<Category>> GetById(CategoryId id, CancellationToken cancellationToken)
    {
        var category = await context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return category ?? Option<Category>.None;
    }

    public async Task<IReadOnlyList<Category>> GetByIds(IReadOnlyList<CategoryId> ids,
        CancellationToken cancellationToken)
    {
        return await context.Categories.Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);
    }

    public async Task<Option<Category>> GetByName(string name, CancellationToken cancellationToken)
    {
        var category = await context.Categories.FirstOrDefaultAsync(c => c.Name == name, cancellationToken);

        return category ?? Option<Category>.None;
    }

    public Task<bool> HasAssets(CategoryId id, CancellationToken cancellationToken)
        => context.AssetCategories.AnyAsync(assetCategory => assetCategory.CategoryId == id, cancellationToken);

    public async Task<Category> Add(Category category, CancellationToken cancellationToken)
    {
        await context.Categories.AddAsync(category, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return category;
    }

    public async Task<Category> Update(Category category, CancellationToken cancellationToken)
    {
        context.Categories.Update(category);
        await context.SaveChangesAsync(cancellationToken);

        return category;
    }

    public async Task Delete(Category category, CancellationToken cancellationToken)
    {
        context.Categories.Remove(category);
        await context.SaveChangesAsync(cancellationToken);
    }
}