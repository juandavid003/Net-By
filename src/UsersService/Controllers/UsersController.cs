using Microsoft.AspNetCore.Mvc;
using UsersService.Services;

namespace UsersService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserDetailDto>>> GetAll()
        => Ok(await _userService.GetAllAsync());

    [HttpGet("stats")]
    public async Task<ActionResult<List<UserStatsDto>>> GetStats()
        => Ok(await _userService.GetStatsAsync());

    [HttpGet("{username}")]
    public async Task<ActionResult<UserDetailDto>> GetByUsername(string username)
    {
        var user = await _userService.GetByUsernameAsync(username);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost]
    public async Task<ActionResult<UserDetailDto>> RegisterUser([FromBody] Register request)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return BadRequest("El username es requerido.");
        }

        var user = await _userService.RegisterAsync(request.Username);
        return CreatedAtAction(nameof(GetByUsername), new { username = user.Username }, user);
    }

    [HttpPost("{username}/assign")]
    public async Task<ActionResult<UserDetailDto>> AssignItem(string username, [FromBody] AssignItemRequest request)
    {
        try
        {
            return Ok(await _userService.AssignItemAsync(username, request));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpPost("{username}/complete")]
    public async Task<ActionResult<UserDetailDto>> CompleteItem(string username, [FromBody] CompleteItemRequest request)
    {
        try
        {
            return Ok(await _userService.CompleteItemAsync(username, request.WorkItemId));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
