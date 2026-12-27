using System.ComponentModel.DataAnnotations;
using GameItemShopApi.Models;

namespace GameItemShopApi.DTOs;

// UpgradeLevel burada yok: her eşya 0. seviyede başlar.
public class InventoryItemInsertDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, StringLength(30)]
    public string Type { get; set; } = "";

    public Rarity Rarity { get; set; }

    [Range(1, 1_000_000)]
    public int Price { get; set; }

    public bool IsForSale { get; set; }

    [Range(1, int.MaxValue)]
    public int GameCharacterId { get; set; }
}

// UpgradeLevel burada da yok: sadece /upgrade ucu ile artar.
public class InventoryItemUpdateDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, StringLength(30)]
    public string Type { get; set; } = "";

    public Rarity Rarity { get; set; }

    [Range(1, 1_000_000)]
    public int Price { get; set; }

    public bool IsForSale { get; set; }
}

public class InventoryItemGetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public Rarity Rarity { get; set; }
    public int Price { get; set; }
    public int UpgradeLevel { get; set; }
    public bool IsForSale { get; set; }
    public int GameCharacterId { get; set; }
    public string GameCharacterName { get; set; } = "";

    // GameCharacter'ın Include ile yüklenmiş olması gerekir.
    public static InventoryItemGetDto From(InventoryItem item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Type = item.Type,
        Rarity = item.Rarity,
        Price = item.Price,
        UpgradeLevel = item.UpgradeLevel,
        IsForSale = item.IsForSale,
        GameCharacterId = item.GameCharacterId,
        GameCharacterName = item.GameCharacter.Name
    };
}
