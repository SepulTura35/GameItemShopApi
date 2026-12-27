using GameItemShopApi.Data;
using GameItemShopApi.DTOs;
using GameItemShopApi.Models;
using GameItemShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameItemShopApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, TokenService tokens, SessionService sessions) : ControllerBase
{
    [HttpPost("signup")]
    public async Task<ActionResult<UserGetDto>> SignUp(UserInsertDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Bu e-posta zaten kayıtlı." });

        var (hash, salt) = PasswordHasher.Hash(dto.Password);
        var user = new User
        {
            Name = dto.Name,
            Email = email,
            PasswordHash = hash,
            PasswordSalt = salt
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, UserGetDto.From(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResultDto>> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

        // Hangisinin yanlış olduğunu söylemiyoruz, yoksa kayıtlı e-postalar tahmin edilebilir.
        if (user is null || !PasswordHasher.Verify(dto.Password, user.PasswordHash, user.PasswordSalt))
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });

        var sessionId = await sessions.StartAsync(user.Id);
        var (token, expiresAt) = tokens.Create(user, sessionId);

        return Ok(new LoginResultDto { Token = token, ExpiresAt = expiresAt, User = UserGetDto.From(user) });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await sessions.EndAsync(User.GetUserId());
        return NoContent();
    }
}
