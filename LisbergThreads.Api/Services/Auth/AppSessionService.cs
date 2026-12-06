using System.Security.Cryptography;
using System.Text;
using LisbergThreads.Api.Data;
using LisbergThreads.Api.Models;
using LisbergThreads.Api.Services.Errors;
using LisbergThreads.Contracts.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LisbergThreads.Api.Services.Auth;

// Sessions for the Lisberg Studio app. Only administrators can sign in. The JWT keeps its one-hour
// lifetime; the refresh token lasts 30 days from the latest refresh and is replaced every time it is used.
public sealed class AppSessionService(AppDbContext db, UserManager<ApplicationUser> userManager,
    JwtTokenService tokens)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);
    private const string AdminRole = "Admin";

    public async Task<AppSessionResponse> SignInAsync(string? email, string? password)
    {
        var user = string.IsNullOrWhiteSpace(email) ? null : await userManager.FindByEmailAsync(email.Trim());
        if (user is null || !user.IsActive || string.IsNullOrEmpty(password)
            || !await userManager.CheckPasswordAsync(user, password))
            throw new ServiceException(ServiceError.Unauthorized, "Forkert e-mail eller adgangskode.");
        if (!await userManager.IsInRoleAsync(user, AdminRole))
            throw new ServiceException(ServiceError.Forbidden, "Lisberg Studio kræver en administratorkonto.");

        return await IssueAsync(user);
    }

    public async Task<AppSessionResponse> RefreshAsync(string? refreshToken)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash)
            ?? throw SessionEnded();
        var now = DateTime.UtcNow;
        if (stored.RevokedAt is not null)
        {
            // A replaced token used again may have been copied: end all of the user's app sessions.
            await db.RefreshTokens.Where(t => t.UserId == stored.UserId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));
            throw SessionEnded();
        }

        // Only one request can use the token, also when two refreshes arrive at the same time.
        var revoked = await db.RefreshTokens.Where(t => t.Id == stored.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));
        if (revoked == 0 || stored.ExpiresAt <= now) throw SessionEnded();

        var user = await userManager.FindByIdAsync(stored.UserId.ToString());
        if (user is null || !user.IsActive
            || !string.Equals(stored.SecurityStamp, await userManager.GetSecurityStampAsync(user), StringComparison.Ordinal)
            || !await userManager.IsInRoleAsync(user, AdminRole))
            throw SessionEnded();

        return await IssueAsync(user);
    }

    public Task SignOutAsync(string? refreshToken)
    {
        var hash = Hash(refreshToken);
        var now = DateTime.UtcNow;
        return db.RefreshTokens.Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));
    }

    private async Task<AppSessionResponse> IssueAsync(ApplicationUser user)
    {
        var now = DateTime.UtcNow;
        // Replaced tokens are kept until they expire, so reuse can still be detected.
        await db.RefreshTokens.Where(t => t.UserId == user.Id && t.ExpiresAt <= now).ExecuteDeleteAsync();

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var expiresAt = now.Add(Lifetime);
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = Hash(refreshToken),
            SecurityStamp = await userManager.GetSecurityStampAsync(user),
            CreatedAt = now,
            ExpiresAt = expiresAt
        });
        await db.SaveChangesAsync();

        var login = await tokens.CreateLoginResponseAsync(user);
        return new AppSessionResponse(login.Token, refreshToken, expiresAt);
    }

    private static string Hash(string? token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty)));

    private static ServiceException SessionEnded() =>
        new(ServiceError.Unauthorized, "Sessionen er udløbet. Log ind igen.");
}
