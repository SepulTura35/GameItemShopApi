using GameItemShopApi.Models;
using GameItemShopApi.Services;
using Microsoft.EntityFrameworkCore;

namespace GameItemShopApi.Data;

public static class DbSeeder
{
    // Migration'ları uygular; veritabanı boşsa admin hesabını ve örnek mağaza verisini ekler.
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (await db.Users.IgnoreQueryFilters().AnyAsync())
            return;

        var (hash, salt) = PasswordHasher.Hash(config["Admin:Password"]!);

        db.Users.Add(new User
        {
            Name = "Admin",
            Email = config["Admin:Email"]!,
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = Roles.Admin,
            GameCharacters =
            [
                new GameCharacter
                {
                    Name = "Demirci Usta", Class = "Warrior", Level = 50,
                    InventoryItems =
                    [
                        new() { Name = "Ejder Kılıcı", Type = "Weapon", Rarity = Rarity.Legendary, Price = 5000, UpgradeLevel = 3, IsForSale = true },
                        new() { Name = "Çelik Kalkan", Type = "Armor", Rarity = Rarity.Rare, Price = 1200, IsForSale = true }
                    ]
                },
                new GameCharacter
                {
                    Name = "Simyacı", Class = "Mage", Level = 35,
                    InventoryItems =
                    [
                        new() { Name = "Can İksiri", Type = "Potion", Rarity = Rarity.Common, Price = 50, IsForSale = true },
                        new() { Name = "Kadim Asa", Type = "Weapon", Rarity = Rarity.Epic, Price = 3000, IsForSale = false }
                    ]
                }
            ]
        });

        await db.SaveChangesAsync();
    }
}
