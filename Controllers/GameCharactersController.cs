using GameItemShopApi.Data;
using GameItemShopApi.DTOs;
using GameItemShopApi.Models;
using GameItemShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameItemShopApi.Controllers;

[ApiController]
[Route("api/gamecharacters")]
public class GameCharactersController(AppDbContext db, ShopCacheService shopCache) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GameCharacterGetDto>>> GetAll()
    {
        var characters = await db.GameCharacters.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        return Ok(characters.Select(GameCharacterGetDto.From));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GameCharacterGetDto>> GetById(int id)
    {
        var character = await db.GameCharacters.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return character is null
            ? NotFound(new { message = "Karakter bulunamadı." })
            : Ok(GameCharacterGetDto.From(character));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<GameCharacterGetDto>> Create(GameCharacterInsertDto dto)
    {
        var character = new GameCharacter
        {
            Name = dto.Name,
            Class = dto.Class,
            UserId = User.GetUserId()
        };

        db.GameCharacters.Add(character);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = character.Id }, GameCharacterGetDto.From(character));
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<GameCharacterGetDto>> Update(int id, GameCharacterUpdateDto dto)
    {
        var character = await db.GameCharacters.FirstOrDefaultAsync(c => c.Id == id);
        if (character is null)
            return NotFound(new { message = "Karakter bulunamadı." });
        if (!User.CanEdit(character))
            return Forbid();

        character.Name = dto.Name;
        character.Class = dto.Class;
        character.Level = dto.Level;
        await db.SaveChangesAsync();

        // Mağaza listesinde satıcı karakterin adı da var, o yüzden cache temizlenir.
        await shopCache.ClearAsync();
        return Ok(GameCharacterGetDto.From(character));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var character = await db.GameCharacters
            .Include(c => c.InventoryItems)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (character is null)
            return NotFound(new { message = "Karakter bulunamadı." });
        if (!User.CanEdit(character))
            return Forbid();

        // Soft delete: karakterle birlikte eşyaları da pasif yapılır.
        character.Ok = false;
        foreach (var item in character.InventoryItems)
            item.Ok = false;
        await db.SaveChangesAsync();

        await shopCache.ClearAsync();
        return NoContent();
    }
}
