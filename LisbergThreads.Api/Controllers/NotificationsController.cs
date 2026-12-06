using System.Security.Claims;
using LisbergThreads.Api.Services.Notifications;
using LisbergThreads.Contracts.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LisbergThreads.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "Admin")]
public class NotificationsController(PushNotificationService notifications) : ControllerBase
{
    [HttpPut("devices")]
    public async Task<IActionResult> RegisterDevice(PushDeviceDto request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        await notifications.RegisterDeviceAsync(userId, request.Token, cancellationToken);
        return NoContent();
    }

    [HttpDelete("devices")]
    public async Task<IActionResult> UnregisterDevice(PushDeviceDto request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        await notifications.UnregisterDeviceAsync(userId, request.Token, cancellationToken);
        return NoContent();
    }
}
