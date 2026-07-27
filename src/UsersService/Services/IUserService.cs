using UsersService.Controllers;

namespace UsersService.Services;

public interface IUserService
{
    Task<UserDetailDto> RegisterAsync(string username);
    Task<List<UserDetailDto>> GetAllAsync();
    Task<UserDetailDto?> GetByUsernameAsync(string username);
    Task<List<UserStatsDto>> GetStatsAsync();
    Task<UserDetailDto> AssignItemAsync(string username, AssignItemRequest request);
    Task<UserDetailDto> CompleteItemAsync(string username, int workItemId);
}
