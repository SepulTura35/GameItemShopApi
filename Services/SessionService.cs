using Microsoft.Extensions.Caching.Distributed;

namespace GameItemShopApi.Services;

// Oturum yönetimi. Her kullanıcının tek aktif oturumu Redis'te "session:{userId}" anahtarında durur.
// Yeni giriş eski oturumu geçersiz kılar, çıkış yapınca anahtar silinir ve token artık çalışmaz.
public class SessionService(IDistributedCache cache)
{
    private static string Key(int userId) => $"session:{userId}";

    public async Task<string> StartAsync(int userId)
    {
        var sessionId = Guid.NewGuid().ToString();
        await cache.SetStringAsync(Key(userId), sessionId, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TokenService.Lifetime
        });
        return sessionId;
    }

    public async Task<bool> IsActiveAsync(int userId, string? sessionId) =>
        sessionId is not null && await cache.GetStringAsync(Key(userId)) == sessionId;

    public Task EndAsync(int userId) => cache.RemoveAsync(Key(userId));
}
