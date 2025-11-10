using DTOs;

namespace Services.Interfaces
{
    public interface IMenuService
    {
        Task<IEnumerable<MenuItemDto>> GetFrontMenuByUserAsync(int userId);
        Task<IEnumerable<string>> GetApiPoliciesByUserAsync(int userId);
    }
}
