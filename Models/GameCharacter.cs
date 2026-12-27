namespace GameItemShopApi.Models;

public class GameCharacter
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Class { get; set; } = "";
    public int Level { get; set; } = 1;
    public bool Ok { get; set; } = true;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    // Bir karakterin birden çok eşyası olabilir (1-N).
    public List<InventoryItem> InventoryItems { get; set; } = [];
}
