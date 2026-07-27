using Microsoft.AspNetCore.Mvc;
using UsersService.Models;
using UsersService.Services;

namespace UsersService.Controllers;

public record RegisterUserRequest(string Username);

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly UserService _userService;

    public UsersController(UserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public ActionResult<List<User>> GetAll() => Ok(_userService.GetAll());

    [HttpGet("{username}")]
    public ActionResult<User> GetByUsername(string username)
    {
        var user = _userService.GetByUsername(username);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost]
    public ActionResult<User> Register([FromBody] RegisterUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return BadRequest("El username es requerido.");
        }

        var user = _userService.Register(request.Username);
        return CreatedAtAction(nameof(GetByUsername), new { username = user.Username }, user);
    }

    [HttpPost("{username}/assign")]
    public ActionResult<User> AssignItem(string username, [FromBody] PendingWorkItem item)
    {
        try
        {
            return Ok(_userService.AssignItem(username, item));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpPost("{username}/complete/{workItemId:int}")]
    public ActionResult<User> CompleteItem(string username, int workItemId)
    {
        try
        {
            return Ok(_userService.CompleteItem(username, workItemId));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
