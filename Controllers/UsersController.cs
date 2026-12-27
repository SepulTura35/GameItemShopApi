using GameItemShopApi.Data;
using GameItemShopApi.DTOs;
using GameItemShopApi.Models;
using GameItemShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameItemShopApi.Controllers;

// Rol denetimi: bu controller'a sadece Admin rolündeki kullanıcılar erişebilir.
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(AppDbContext db, SessionService sessions, ShopCacheService shopCache) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UserGetDto>>> GetAll()
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
        return Ok(users.Select(UserGetDto.From));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserGetDto>> Update(int id, UserUpdateDto dto)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound(new { message = "Kullanıcı bulunamadı." });

        var roleChanged = user.Role != dto.Role;
        user.Name = dto.Name;
        user.Role = dto.Role;
        await db.SaveChangesAsync();

        // Rol token'ın içinde yazılı. Rol değişince eski token geçersiz olsun diye oturumu kapatıyoruz.
        if (roleChanged)
            await sessions.EndAsync(id);

        return Ok(UserGetDto.From(user));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == User.GetUserId())
            return BadRequest(new { message = "Kendi hesabını silemezsin." });

        var user = await db.Users
            .Include(u => u.GameCharacters)
            .ThenInclude(c => c.InventoryItems)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound(new { message = "Kullanıcı bulunamadı." });

        // Soft delete: kullanıcıyla birlikte karakterleri ve eşyaları da pasif yapılır.
        user.Ok = false;
        foreach (var character in user.GameCharacters)
        {
            character.Ok = false;
            foreach (var item in character.InventoryItems)
                item.Ok = false;
        }
        await db.SaveChangesAsync();

        await sessions.EndAsync(id);
        await shopCache.ClearAsync();
        return NoContent();
    }
}
