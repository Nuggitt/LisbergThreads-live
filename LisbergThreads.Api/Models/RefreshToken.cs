using LisbergThreads.Api.Data;

namespace LisbergThreads.Api.Models;

// A long-lived Lisberg Studio session. Only the SHA-256 hash of the token is stored.
// A used token is revoked and replaced, so a copied token stops working at the next refresh.
public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;

    // The user's security stamp when issued; a password or profile change ends the session.
    public string SecurityStamp { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
