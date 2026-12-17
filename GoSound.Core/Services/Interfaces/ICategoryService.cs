namespace GoSound.Core.Services.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync();
    Task<bool> ExistsAsync(int id);
}
