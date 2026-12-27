using GameItemShopApi.Data;
using GameItemShopApi.DTOs;
using GameItemShopApi.Models;
using GameItemShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameItemShopApi.Controllers;

[ApiController]
[Route("api/inventoryitems")]
public class InventoryItemsController(AppDbContext db, ShopCacheService shopCache) : ControllerBase
{
    // Mağaza: satıştaki eşyalar. En sık çağrılan uç olduğu için Redis'te cache'lenir.
    // X-Cache başlığı verinin nereden geldiğini gösterir: HIT = Redis, MISS = SQL Server.
    [HttpGet("shop")]
    public async Task<ActionResult<List<InventoryItemGetDto>>> GetShop()
    {
        var cached = await shopCache.GetAsync();
        if (cached is not null)
        {
            Response.Headers["X-Cache"] = "HIT";
            return Ok(cached);
        }

        var items = await db.InventoryItems
            .AsNoTracking()
            .Include(i => i.GameCharacter)
            .Where(i => i.IsForSale)
            .OrderBy(i => i.Price)
            .ToListAsync();

        var result = items.Select(InventoryItemGetDto.From).ToList();
        await shopCache.SetAsync(result);

        Response.Headers["X-Cache"] = "MISS";
        return Ok(result);
    }

    // Tüm eşyalar. gameCharacterId verilirse sadece o karakterin envanteri döner.
    [HttpGet]
    public async Task<ActionResult<List<InventoryItemGetDto>>> GetAll(int? gameCharacterId)
    {
        var query = db.InventoryItems.AsNoTracking().Include(i => i.GameCharacter).AsQueryable();
        if (gameCharacterId is not null)
            query = query.Where(i => i.GameCharacterId == gameCharacterId);

        var items = await query.OrderBy(i => i.Id).ToListAsync();
        return Ok(items.Select(InventoryItemGetDto.From));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InventoryItemGetDto>> GetById(int id)
    {
        var item = await FindAsync(id);
        return item is null
            ? NotFound(new { message = "Eşya bulunamadı." })
            : Ok(InventoryItemGetDto.From(item));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<InventoryItemGetDto>> Create(InventoryItemInsertDto dto)
    {
        var character = await db.GameCharacters.FirstOrDefaultAsync(c => c.Id == dto.GameCharacterId);
        if (character is null)
            return NotFound(new { message = "Karakter bulunamadı." });
        if (!User.CanEdit(character))
            return Forbid();

        var item = new InventoryItem
        {
            Name = dto.Name,
            Type = dto.Type,
            Rarity = dto.Rarity,
            Price = dto.Price,
            IsForSale = dto.IsForSale,
            GameCharacter = character
        };

        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();
        await shopCache.ClearAsync();

        return CreatedAtAction(nameof(GetById), new { id = item.Id }, InventoryItemGetDto.From(item));
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<InventoryItemGetDto>> Update(int id, InventoryItemUpdateDto dto)
    {
        var item = await FindAsync(id);
        if (item is null)
            return NotFound(new { message = "Eşya bulunamadı." });
        if (!User.CanEdit(item.GameCharacter))
            return Forbid();

        item.Name = dto.Name;
        item.Type = dto.Type;
        item.Rarity = dto.Rarity;
        item.Price = dto.Price;
        item.IsForSale = dto.IsForSale;
        await db.SaveChangesAsync();
        await shopCache.ClearAsync();

        return Ok(InventoryItemGetDto.From(item));
    }

    // Özel işlem: eşyanın seviyesini 1 artırır, en fazla 10 olabilir.
    [Authorize]
    [HttpPost("{id:int}/upgrade")]
    public async Task<ActionResult<InventoryItemGetDto>> Upgrade(int id)
    {
        var item = await FindAsync(id);
        if (item is null)
            return NotFound(new { message = "Eşya bulunamadı." });
        if (!User.CanEdit(item.GameCharacter))
            return Forbid();
        if (item.UpgradeLevel >= InventoryItem.MaxUpgradeLevel)
            return BadRequest(new { message = $"Eşya zaten en yüksek seviyede ({InventoryItem.MaxUpgradeLevel})." });

        item.UpgradeLevel++;
        await db.SaveChangesAsync();
        await shopCache.ClearAsync();

        return Ok(InventoryItemGetDto.From(item));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await FindAsync(id);
        if (item is null)
            return NotFound(new { message = "Eşya bulunamadı." });
        if (!User.CanEdit(item.GameCharacter))
            return Forbid();

        // Soft delete: satır silinmez, Ok = false yapılır.
        item.Ok = false;
        await db.SaveChangesAsync();
        await shopCache.ClearAsync();

        return NoContent();
    }

    private Task<InventoryItem?> FindAsync(int id) =>
        db.InventoryItems.Include(i => i.GameCharacter).FirstOrDefaultAsync(i => i.Id == id);
}
