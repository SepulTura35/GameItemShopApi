using GameItemShopApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameItemShopApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<GameCharacter> GameCharacters => Set<GameCharacter>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(100);
            user.Property(u => u.Email).HasMaxLength(200);
            user.Property(u => u.Role).HasMaxLength(20);

            // Aynı e-posta iki aktif kullanıcıda olamaz. Silinen kullanıcının e-postası tekrar kullanılabilir.
            user.HasIndex(u => u.Email).IsUnique().HasFilter("[Ok] = 1");

            // Global filtre: tüm sorgulara otomatik "WHERE Ok = 1" ekler.
            user.HasQueryFilter(u => u.Ok);
        });

        modelBuilder.Entity<GameCharacter>(character =>
        {
            character.Property(c => c.Name).HasMaxLength(50);
            character.Property(c => c.Class).HasMaxLength(30);
            character.HasQueryFilter(c => c.Ok);

            character.HasOne(c => c.User)
                .WithMany(u => u.GameCharacters)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryItem>(item =>
        {
            item.Property(i => i.Name).HasMaxLength(100);
            item.Property(i => i.Type).HasMaxLength(30);
            item.Property(i => i.Rarity).HasConversion<string>().HasMaxLength(20);
            item.HasQueryFilter(i => i.Ok);

            // Mağaza sorgusunu hızlandırır: sadece satıştaki eşyaları, fiyata göre sıralı tutar.
            item.HasIndex(i => i.Price).HasFilter("[IsForSale] = 1 AND [Ok] = 1");

            item.HasOne(i => i.GameCharacter)
                .WithMany(c => c.InventoryItems)
                .HasForeignKey(i => i.GameCharacterId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
