using System.Text.Json;
using GameItemShopApi.DTOs;
using Microsoft.Extensions.Caching.Distributed;

namespace GameItemShopApi.Services;

// Mağaza listesini Redis'te JSON olarak saklar.
public class ShopCacheService(IDistributedCache cache)
{
    private const string Key = "shop:items";

    public async Task<List<InventoryItemGetDto>?> GetAsync()
    {
        var json = await cache.GetStringAsync(Key);
        return json is null ? null : JsonSerializer.Deserialize<List<InventoryItemGetDto>>(json);
    }

    public Task SetAsync(List<InventoryItemGetDto> items) =>
        cache.SetStringAsync(Key, JsonSerializer.Serialize(items), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        });

    // Cache invalidation: veri değişince çağrılır, sonraki GET veritabanından okur.
    public Task ClearAsync() => cache.RemoveAsync(Key);
}
