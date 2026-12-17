namespace GoSound.Core.Services.Catalog;

public class CategoryService(ApplicationDbContext db) : ICategoryService
{
    public Task<List<CategoryDto>> GetAllAsync() =>
        db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync();

    public Task<bool> ExistsAsync(int id) => db.Categories.AnyAsync(c => c.Id == id);
}
