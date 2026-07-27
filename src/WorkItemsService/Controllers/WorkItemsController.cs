using Microsoft.AspNetCore.Mvc;
using WorkItemsService.Models;
using WorkItemsService.Services;

namespace WorkItemsService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WorkItemsController : ControllerBase
{
    private readonly WorkItemService _workItemService;

    public WorkItemsController(WorkItemService workItemService)
    {
        _workItemService = workItemService;
    }

    [HttpGet]
    public ActionResult<List<WorkItem>> GetAll() => Ok(_workItemService.GetAll());

    [HttpGet("{id:int}")]
    public ActionResult<WorkItem> GetById(int id)
    {
        var item = _workItemService.GetById(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("by-user/{username}")]
    public ActionResult<List<WorkItem>> GetByUsername(string username) => Ok(_workItemService.GetByUsername(username));

    [HttpPost]
    public async Task<ActionResult<WorkItem>> Create([FromBody] WorkItem item, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(item.Title))
        {
            return BadRequest("El título es requerido.");
        }

        var created = await _workItemService.CreateAsync(item, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<WorkItem>> Complete(int id, CancellationToken ct)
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
