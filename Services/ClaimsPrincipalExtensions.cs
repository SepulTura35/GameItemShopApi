using System.Security.Claims;
using GameItemShopApi.Models;

namespace GameItemShopApi.Services;

public static class ClaimsPrincipalExtensions
{
    // Token'daki kullanıcı Id'si.
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Oyuncu sadece kendi verisini, Admin herkesin verisini değiştirebilir.
    public static bool CanEdit(this ClaimsPrincipal user, GameCharacter character) =>
        user.IsInRole(Roles.Admin) || character.UserId == user.GetUserId();
}
