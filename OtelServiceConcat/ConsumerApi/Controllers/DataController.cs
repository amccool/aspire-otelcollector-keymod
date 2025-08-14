using System.Diagnostics;
using ConsumerApi.Models;
using ConsumerApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ConsumerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DataController : ControllerBase
{
    private readonly DataCacheService _cacheService;
    private readonly ILogger<DataController> _logger;
    private readonly ActivitySource _activitySource;

    public DataController(DataCacheService cacheService, ILogger<DataController> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
        _activitySource = new ActivitySource("ConsumerApi.DataController");
    }

    [HttpPost("batch")]
    public IActionResult ReceiveBatch([FromBody] List<CachedDataItem> items)
    {
        using var activity = _activitySource.StartActivity("ReceiveDataBatch", ActivityKind.Server);
        activity?.SetTag("batch.size", items.Count);
        
        if (items == null || !items.Any())
        {
            activity?.SetTag("result", "bad_request");
            _logger.LogWarning("Received empty batch");
            return BadRequest("No items provided");
        }

        try
        {
            _cacheService.AddOrUpdateBatch(items);
            
            activity?.SetTag("result", "success");
            _logger.LogInformation("Successfully received and cached {Count} items", items.Count);
            
            return Ok(new { message = $"Successfully cached {items.Count} items", count = items.Count });
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            _logger.LogError(ex, "Error caching batch of {Count} items", items.Count);
            return StatusCode(500, "Error processing batch");
        }
    }

    [HttpGet]
    public ActionResult<IEnumerable<CachedDataItem>> GetAll()
    {
        using var activity = _activitySource.StartActivity("GetAllCachedData", ActivityKind.Server);
        
        var items = _cacheService.GetAll();
        var itemsList = items.ToList();
        
        activity?.SetTag("items.count", itemsList.Count);
        _logger.LogInformation("Retrieved {Count} cached items", itemsList.Count);
        
        return Ok(itemsList);
    }

    [HttpGet("{id:int}")]
    public ActionResult<CachedDataItem> GetById(int id)
    {
        using var activity = _activitySource.StartActivity("GetCachedDataById", ActivityKind.Server);
        activity?.SetTag("data.id", id);
        
        var item = _cacheService.GetById(id);
        
        if (item == null)
        {
            activity?.SetTag("result", "not_found");
            _logger.LogWarning("Cached item with id {Id} not found", id);
            return NotFound();
        }

        activity?.SetTag("result", "found");
        return Ok(item);
    }

    [HttpGet("stats")]
    public ActionResult<Dictionary<string, object>> GetCacheStatistics()
    {
        using var activity = _activitySource.StartActivity("GetCacheStatistics", ActivityKind.Server);
        
        var stats = _cacheService.GetCacheStatistics();
        
        activity?.SetTag("total_items", stats["TotalItems"]);
        _logger.LogInformation("Retrieved cache statistics");
        
        return Ok(stats);
    }

    [HttpDelete("clear")]
    public IActionResult ClearCache()
    {
        using var activity = _activitySource.StartActivity("ClearCacheEndpoint", ActivityKind.Server);
        
        _cacheService.ClearCache();
        
        activity?.SetTag("result", "success");
        _logger.LogWarning("Cache cleared via API endpoint");
        
        return Ok(new { message = "Cache cleared successfully" });
    }
}