using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using KlinikM.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KlinikM.Mcp;

/// <summary>
/// /mcp uç noktasına gelen istekleri X-Mcp-Api-Key veya Authorization: Bearer &lt;token&gt;
/// başlığı üzerinden doğrulayan özel ASP.NET Core kimlik doğrulama işleyicisi.
/// </summary>
public class McpApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpApiKey";
    public const string PolicyName = "McpPolicy";
    public const string HeaderName = "X-Mcp-Api-Key";

    private readonly UserManager<ApplicationUser> _userManager;

    public McpApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // 1. Önce X-Mcp-Api-Key başlığına, yoksa Authorization: Bearer <token> başlığına bak.
        string? apiKey = null;

        if (Request.Headers.TryGetValue(HeaderName, out var apiKeyHeader))
        {
            apiKey = apiKeyHeader.FirstOrDefault()?.Trim();
        }

        if (string.IsNullOrWhiteSpace(apiKey) &&
            Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var rawAuth = authHeader.FirstOrDefault()?.Trim();
            if (!string.IsNullOrWhiteSpace(rawAuth) &&
                rawAuth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                apiKey = rawAuth["Bearer ".Length..].Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return AuthenticateResult.Fail("MCP API anahtarı eksik.");
        }

        // 2. Veritabanında bu benzersiz McpApiKey değerine sahip kullanıcıyı bul.
        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.McpApiKey == apiKey);

        if (user is null)
        {
            return AuthenticateResult.Fail("Geçersiz MCP API anahtarı.");
        }

        // 3. Kullanıcının kimlik ve rol taleplerini (Claims) oluştur.
        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    /// <summary>
    /// Yetkisiz MCP isteklerinde Login sayfasına 302 yönlendirme yerine doğrudan 401 Unauthorized JSON döner.
    /// </summary>
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/json; charset=utf-8";
        Response.Headers.WWWAuthenticate = "Bearer realm=\"KlinikM-MCP\"";

        var payload = JsonSerializer.Serialize(new
        {
            status = StatusCodes.Status401Unauthorized,
            error = "Yetkisiz MCP erişimi. Geçerli bir 'X-Mcp-Api-Key' veya 'Authorization: Bearer <token>' başlığı gönderiniz."
        });

        await Response.WriteAsync(payload);
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/json; charset=utf-8";

        var payload = JsonSerializer.Serialize(new
        {
            status = StatusCodes.Status403Forbidden,
            error = "Bu MCP işlemi için yetkiniz bulunmamaktadır."
        });

        await Response.WriteAsync(payload);
    }
}
