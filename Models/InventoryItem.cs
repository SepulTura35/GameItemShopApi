namespace GameItemShopApi.Models;

public class InventoryItem
{
    public const int MaxUpgradeLevel = 10;

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public Rarity Rarity { get; set; }
    public int Price { get; set; }
    public int UpgradeLevel { get; set; }

    // true ise eşya mağazada (shop) listelenir.
    public bool IsForSale { get; set; }
    public bool Ok { get; set; } = true;

    public int GameCharacterId { get; set; }
    public GameCharacter GameCharacter { get; set; } = null!;
}

public enum Rarity
{
    Common,
    Rare,
    Epic,
    Legendary
}
