using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services;

public class McpTokenService
{
    public const string LoginProvider = "Mcp";
    public const string TokenName = "AccessToken";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public McpTokenService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public async Task<string> GetOrCreateTokenAsync(ApplicationUser user)
    {
        var existing = await _userManager.GetAuthenticationTokenAsync(user, LoginProvider, TokenName);
        if (!string.IsNullOrWhiteSpace(existing))
        {
            return existing;
        }

        var token = GenerateRandomToken();
        var result = await _userManager.SetAuthenticationTokenAsync(user, LoginProvider, TokenName, token);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("MCP token kaydedilemedi.");
        }

        return token;
    }

    public async Task<string> RegenerateTokenAsync(ApplicationUser user)
    {
        var token = GenerateRandomToken();
        var result = await _userManager.SetAuthenticationTokenAsync(user, LoginProvider, TokenName, token);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("MCP token yenilenemedi.");
        }

        return token;
    }

    public async Task<ApplicationUser?> ValidateTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var cleanToken = token.Trim();
        var tokenEntry = await _context.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t =>
                t.LoginProvider == LoginProvider
                && t.Name == TokenName
                && t.Value == cleanToken);

        if (tokenEntry is null)
        {
            return null;
        }

        return await _userManager.FindByIdAsync(tokenEntry.UserId);
    }

    private static string GenerateRandomToken()
    {
        return Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    }
}
