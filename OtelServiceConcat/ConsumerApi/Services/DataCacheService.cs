using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using ConsumerApi.Models;
using Microsoft.Extensions.Caching.Memory;

namespace ConsumerApi.Services;

public class DataCacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<DataCacheService> _logger;
    private readonly ActivitySource _activitySource;
    private readonly Meter _meter;
    private readonly Counter<int> _itemsAddedCounter;
    private readonly Counter<int> _itemsRetrievedCounter;
    private readonly ObservableGauge<int> _cachedItemsGauge;
    private readonly ConcurrentDictionary<int, CachedDataItem> _allCachedItems;

    public DataCacheService(IMemoryCache cache, ILogger<DataCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
        _activitySource = new ActivitySource("ConsumerApi.DataCache");
        _meter = new Meter("ConsumerApi.Metrics", "1.0");
        
        _itemsAddedCounter = _meter.CreateCounter<int>("cache.items.added", "items", "Number of items added to cache");
        _itemsRetrievedCounter = _meter.CreateCounter<int>("cache.items.retrieved", "items", "Number of items retrieved from cache");
        _allCachedItems = new ConcurrentDictionary<int, CachedDataItem>();
        
        _cachedItemsGauge = _meter.CreateObservableGauge<int>("cache.items.total", 
            () => _allCachedItems.Count, "items", "Total number of items in cache");
    }

    public void AddOrUpdateBatch(IEnumerable<CachedDataItem> items)
    {
        using var activity = _activitySource.StartActivity("AddBatchToCache", ActivityKind.Internal);
        
        var itemsList = items.ToList();
        activity?.SetTag("batch.size", itemsList.Count);
        
        foreach (var item in itemsList)
        {
            item.CachedAt = DateTime.UtcNow;
            var cacheKey = $"data_item_{item.Id}";
            
            _cache.Set(cacheKey, item, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(5),
                AbsoluteExpiration = DateTimeOffset.UtcNow.AddHours(1)
            });
            
            _allCachedItems.AddOrUpdate(item.Id, item, (key, oldValue) => item);
        }
        
        _itemsAddedCounter.Add(itemsList.Count, 
            new KeyValuePair<string, object?>("batch", true));
        
        _logger.LogInformation("Added {Count} items to cache", itemsList.Count);
    }

    public CachedDataItem? GetById(int id)
    {
        using var activity = _activitySource.StartActivity("GetFromCache", ActivityKind.Internal);
        activity?.SetTag("item.id", id);
        
        var cacheKey = $"data_item_{id}";
        
        if (_cache.TryGetValue<CachedDataItem>(cacheKey, out var item))
        {
            activity?.SetTag("cache.hit", true);
            _itemsRetrievedCounter.Add(1, 
                new KeyValuePair<string, object?>("hit", true));
            _logger.LogDebug("Cache hit for item {Id}", id);
            return item;
        }
        
        activity?.SetTag("cache.hit", false);
        _logger.LogDebug("Cache miss for item {Id}", id);
        return null;
    }

    public IEnumerable<CachedDataItem> GetAll()
    {
        using var activity = _activitySource.StartActivity("GetAllFromCache", ActivityKind.Internal);
        
        var items = _allCachedItems.Values.ToList();
        
        activity?.SetTag("items.count", items.Count);
        _itemsRetrievedCounter.Add(items.Count, 
            new KeyValuePair<string, object?>("bulk", true));
        
        _logger.LogInformation("Retrieved {Count} items from cache", items.Count);
        return items;
    }

    public Dictionary<string, object> GetCacheStatistics()
    {
        using var activity = _activitySource.StartActivity("GetCacheStats", ActivityKind.Internal);
        
        var stats = new Dictionary<string, object>
        {
            ["TotalItems"] = _allCachedItems.Count,
            ["Categories"] = _allCachedItems.Values
                .GroupBy(x => x.Category)
                .ToDictionary(g => g.Key, g => g.Count()),
            ["OldestItem"] = _allCachedItems.Values
                .OrderBy(x => x.CachedAt)
                .FirstOrDefault()?.CachedAt ?? DateTime.MinValue,
            ["NewestItem"] = _allCachedItems.Values
                .OrderByDescending(x => x.CachedAt)
                .FirstOrDefault()?.CachedAt ?? DateTime.MinValue
        };
        
        return stats;
    }

    public void ClearCache()
    {
        using var activity = _activitySource.StartActivity("ClearCache", ActivityKind.Internal);
        
        var count = _allCachedItems.Count;
        _allCachedItems.Clear();
        
        activity?.SetTag("items.cleared", count);
        _logger.LogWarning("Cache cleared. {Count} items removed", count);
    }
}