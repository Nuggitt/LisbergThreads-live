using System.Globalization;
using LisbergThreads.Api.Data;
using LisbergThreads.Api.Models;
using LisbergThreads.Api.Services.Errors;
using LisbergThreads.Contracts.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LisbergThreads.Api.Services.Notifications;

// Phones registered by administrators in Lisberg Studio, and the notification sent when an order is placed.
public sealed class PushNotificationService(AppDbContext db, UserManager<ApplicationUser> userManager,
    FirebaseMessagingClient firebase, ILogger<PushNotificationService> logger)
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    // A token belongs to one phone; signing in as another admin on the same phone moves it.
    public async Task RegisterDeviceAsync(Guid userId, string? token, CancellationToken cancellationToken)
    {
        var value = ValidateToken(token);
        var device = await db.PushDevices.SingleOrDefaultAsync(d => d.Token == value, cancellationToken);
        if (device is null)
            db.PushDevices.Add(new PushDevice
                { Id = Guid.NewGuid(), UserId = userId, Token = value, UpdatedAt = DateTime.UtcNow });
        else
        {
            device.UserId = userId;
            device.UpdatedAt = DateTime.UtcNow;
        }

        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The same phone registered twice at once; the other request stored it.
        }
    }

    public Task UnregisterDeviceAsync(Guid userId, string? token, CancellationToken cancellationToken)
    {
        var value = ValidateToken(token);
        return db.PushDevices.Where(d => d.Token == value && d.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task SendNewOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new { o.FirstName, o.LastName, o.Total, Items = o.OrderItems.Sum(i => i.Quantity) })
            .SingleOrDefaultAsync(cancellationToken);
        if (order is null) return;

        var adminIds = (await userManager.GetUsersInRoleAsync("Admin"))
            .Where(u => u.IsActive).Select(u => u.Id).ToList();
        var devices = await db.PushDevices.Where(d => adminIds.Contains(d.UserId)).ToListAsync(cancellationToken);
        if (devices.Count == 0) return;

        var title = "Ny ordre";
        var body = string.Create(Danish,
            $"{order.FirstName} {order.LastName} · {order.Items} {(order.Items == 1 ? "vare" : "varer")} · {order.Total:N2} kr.");
        var data = new Dictionary<string, string> { ["orderId"] = orderId.ToString() };
        foreach (var device in devices)
        {
            if (await firebase.SendAsync(device.Token, title, body, data, cancellationToken) == PushResult.InvalidToken)
                db.PushDevices.Remove(device);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Notifikation om ny ordre sendt til {Count} enhed(er).", devices.Count);
    }

    private static string ValidateToken(string? token)
    {
        var value = token?.Trim() ?? string.Empty;
        if (value.Length is 0 or > PushDeviceRules.TokenMaxLength || value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
            throw new ServiceException(ServiceError.Invalid, "Ugyldigt notifikationstoken.");
        return value;
    }
}
