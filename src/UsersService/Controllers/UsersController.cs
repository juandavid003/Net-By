using Microsoft.AspNetCore.Mvc;
using UsersService.Dtos;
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

    /// <summary>Lista todos los usuarios registrados con sus contadores y lista de pendientes ordenada.</summary>
    [HttpGet]
    public async Task<ActionResult<List<UserDetailDto>>> GetAll()
        => Ok(await _userService.GetAllAsync());

    /// <summary>Estadísticas mínimas usadas por WorkItemsService para el algoritmo de distribución.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<List<UserStatsDto>>> GetStats()
        => Ok(await _userService.GetStatsAsync());

    [HttpGet("{username}")]
    public async Task<ActionResult<UserDetailDto>> GetByUsername(string username)
    {
        var user = await _userService.GetByUsernameAsync(username);
        return user is null ? NotFound() : Ok(user);
    }

    /// <summary>
    /// Registra la referencia de un usuario que ya existe en otro sistema
    /// (aquí solo se controla su carga de ítems de trabajo).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<UserDetailDto>> Register([FromBody] RegisterUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return BadRequest("El username es requerido.");
        }

        var user = await _userService.RegisterAsync(request.Username);
        return CreatedAtAction(nameof(GetByUsername), new { username = user.Username }, user);
    }

    /// <summary>Llamado por WorkItemsService tras decidir la asignación de un ítem.</summary>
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

    /// <summary>Llamado por WorkItemsService cuando un ítem del usuario se marca como completado.</summary>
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
