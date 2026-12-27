using System.ComponentModel.DataAnnotations;
using GameItemShopApi.Models;

namespace GameItemShopApi.DTOs;

// Kayıt olurken (SignUp) alınan veri. Role burada yok: herkes Player olarak başlar.
public class UserInsertDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = "";
}

public class UserUpdateDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, RegularExpression($"^({Roles.Admin}|{Roles.Player})$", ErrorMessage = "Role 'Admin' veya 'Player' olmalı.")]
    public string Role { get; set; } = Roles.Player;
}

// Dışarı dönen veri. Hash ve Salt bilerek yok.
public class UserGetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";

    public static UserGetDto From(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role
    };
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public class LoginResultDto
{
    public string Token { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public UserGetDto User { get; set; } = null!;
}
