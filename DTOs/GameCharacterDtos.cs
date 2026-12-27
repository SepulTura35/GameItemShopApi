using System.ComponentModel.DataAnnotations;
using GameItemShopApi.Models;

namespace GameItemShopApi.DTOs;

// UserId burada yok: karakterin sahibi istekten değil, token'dan belirlenir.
public class GameCharacterInsertDto
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, StringLength(30)]
    public string Class { get; set; } = "";
}

public class GameCharacterUpdateDto
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, StringLength(30)]
    public string Class { get; set; } = "";

    [Range(1, 100)]
    public int Level { get; set; } = 1;
}

public class GameCharacterGetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Class { get; set; } = "";
    public int Level { get; set; }
    public int UserId { get; set; }

    public static GameCharacterGetDto From(GameCharacter character) => new()
    {
        Id = character.Id,
        Name = character.Name,
        Class = character.Class,
        Level = character.Level,
        UserId = character.UserId
    };
}
