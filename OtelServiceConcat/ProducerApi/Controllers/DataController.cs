using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProducerApi.Data;
using ProducerApi.Models;

namespace ProducerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DataController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<DataController> _logger;
    private readonly ActivitySource _activitySource;

    public DataController(AppDbContext context, ILogger<DataController> logger)
    {
        _context = context;
        _logger = logger;
        _activitySource = new ActivitySource("ProducerApi.DataController");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DataItem>>> GetAll()
    {
        using var activity = _activitySource.StartActivity("GetAllData", ActivityKind.Server);
        
        var items = await _context.DataItems.ToListAsync();
        
        activity?.SetTag("items.count", items.Count);
        _logger.LogInformation("Retrieved {Count} data items", items.Count);
        
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DataItem>> GetById(int id)
    {
        using var activity = _activitySource.StartActivity("GetDataById", ActivityKind.Server);
        activity?.SetTag("data.id", id);
        
        var item = await _context.DataItems.FindAsync(id);
        
        if (item == null)
        {
            activity?.SetTag("result", "not_found");
            _logger.LogWarning("Data item with id {Id} not found", id);
            return NotFound();
        }

        activity?.SetTag("result", "found");
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<DataItem>> Create(DataItem item)
    {
        using var activity = _activitySource.StartActivity("CreateData", ActivityKind.Server);
        activity?.SetTag("data.name", item.Name);
        activity?.SetTag("data.category", item.Category);
        
        item.CreatedAt = DateTime.UtcNow;
        item.LastUpdated = DateTime.UtcNow;
        
        _context.DataItems.Add(item);
        await _context.SaveChangesAsync();
        
        activity?.SetTag("data.id", item.Id);
        _logger.LogInformation("Created new data item with id {Id}", item.Id);
        
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, DataItem item)
    {
        using var activity = _activitySource.StartActivity("UpdateData", ActivityKind.Server);
        activity?.SetTag("data.id", id);
        
        if (id != item.Id)
        {
            activity?.SetTag("result", "bad_request");
            return BadRequest();
        }

        item.LastUpdated = DateTime.UtcNow;
        _context.Entry(item).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
            activity?.SetTag("result", "success");
            _logger.LogInformation("Updated data item with id {Id}", id);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await DataItemExists(id))
            {
                activity?.SetTag("result", "not_found");
                return NotFound();
            }
            throw;
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        using var activity = _activitySource.StartActivity("DeleteData", ActivityKind.Server);
        activity?.SetTag("data.id", id);
        
        var item = await _context.DataItems.FindAsync(id);
        if (item == null)
        {
            activity?.SetTag("result", "not_found");
            return NotFound();
        }

        _context.DataItems.Remove(item);
        await _context.SaveChangesAsync();
        
        activity?.SetTag("result", "success");
        _logger.LogInformation("Deleted data item with id {Id}", id);
        
        return NoContent();
    }

    private async Task<bool> DataItemExists(int id)
    {
        return await _context.DataItems.AnyAsync(e => e.Id == id);
    }
}