using Domain.Category;
using LanguageExt;

namespace Application.Common.Interfaces;

public interface ICategoryRepository
{
    Task<Option<Category>> GetById(CategoryId id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Category>> GetByIds(IReadOnlyList<CategoryId> ids, CancellationToken cancellationToken);

    Task<Option<Category>> GetByName(string name, CancellationToken cancellationToken);
    Task<bool> HasAssets(CategoryId id, CancellationToken cancellationToken);

    Task<Category> Add(Category category, CancellationToken cancellationToken);
    Task<Category> Update(Category category, CancellationToken cancellationToken);
    Task Delete(Category category, CancellationToken cancellationToken);
}