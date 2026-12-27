namespace GameItemShopApi.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public byte[] PasswordSalt { get; set; } = [];
    public byte[] PasswordHash { get; set; } = [];
    public string Role { get; set; } = Roles.Player;

    // Soft delete: silinen kayıtta false olur, satır veritabanında kalır.
    public bool Ok { get; set; } = true;

    // Bir kullanıcının birden çok karakteri olabilir (1-N).
    public List<GameCharacter> GameCharacters { get; set; } = [];
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Player = "Player";
}
