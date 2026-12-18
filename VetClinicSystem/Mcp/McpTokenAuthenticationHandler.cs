using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services;

namespace VetClinicSystem.Mcp;

public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpToken";

    private readonly McpTokenService _mcpTokenService;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        McpTokenService mcpTokenService,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _mcpTokenService = mcpTokenService;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? token = null;
        bool hasHeader = false;

        if (Request.Headers.TryGetValue("Authorization", out var authValues))
        {
            var authHeader = authValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(authHeader)
                && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                hasHeader = true;
                token = authHeader["Bearer ".Length..].Trim();
            }
        }

        if (!hasHeader && Request.Headers.TryGetValue("X-Mcp-Token", out var customValues))
        {
            hasHeader = true;
            token = customValues.FirstOrDefault()?.Trim();
        }

        if (!hasHeader)
        {
            return AuthenticateResult.NoResult();
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticateResult.Fail("Geçersiz MCP token.");
        }

        var user = await _mcpTokenService.ValidateTokenAsync(token);
        if (user is null)
        {
            return AuthenticateResult.Fail("Geçersiz MCP token.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.FullName),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("FullName", user.FullName)
        };

        var roles = await _userManager.GetRolesAsync(user);
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }
}
