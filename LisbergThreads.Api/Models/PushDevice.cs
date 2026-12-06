using LisbergThreads.Api.Data;

namespace LisbergThreads.Api.Models;

// A phone running Lisberg Studio that receives push notifications about new orders.
public sealed class PushDevice
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    // Firebase Cloud Messaging registration token.
    public string Token { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
