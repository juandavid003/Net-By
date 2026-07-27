using Microsoft.AspNetCore.Mvc;
using WorkItemsService.Dtos;
using WorkItemsService.Services;

namespace WorkItemsService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WorkItemsController : ControllerBase
{
    private readonly IWorkItemService _workItemService;

    public WorkItemsController(IWorkItemService workItemService)
    {
        _workItemService = workItemService;
    }

    [HttpGet]
    public async Task<ActionResult<List<WorkItemResponse>>> GetAll()
        => Ok(await _workItemService.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkItemResponse>> GetById(int id)
    {
        var item = await _workItemService.GetByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("by-user/{username}")]
    public async Task<ActionResult<List<WorkItemResponse>>> GetByUsername(string username)
        => Ok(await _workItemService.GetByUsernameAsync(username));

    /// <summary>Crea un ítem de trabajo y dispara el algoritmo de distribución para asignarlo.</summary>
    [HttpPost]
    public async Task<ActionResult<WorkItemResponse>> Create([FromBody] CreateWorkItemRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest("El título es requerido.");
        }

        var created = await _workItemService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<WorkItemResponse>> Complete(int id, CancellationToken ct)
    {
        try
        {
            return Ok(await _workItemService.CompleteAsync(id, ct));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }
}
