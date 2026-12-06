using System.Threading.Channels;

namespace LisbergThreads.Api.Services.Notifications;

// New orders waiting for a push notification. Checkout only enqueues after its transaction has
// committed, so a slow or failing Firebase never delays or rolls back an order.
// Queued notifications are lost if the application restarts before they are sent.
public sealed class OrderNotificationQueue
{
    private readonly Channel<Guid> _orders = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(Guid orderId) => _orders.Writer.TryWrite(orderId);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        _orders.Reader.ReadAllAsync(cancellationToken);
}

public sealed class OrderNotificationWorker(OrderNotificationQueue queue, IServiceScopeFactory scopes,
    FirebaseMessagingClient firebase, ILogger<OrderNotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!firebase.IsConfigured)
            logger.LogInformation("Firebase er ikke konfigureret; der sendes ingen notifikationer om nye ordrer.");

        await foreach (var orderId in queue.ReadAllAsync(stoppingToken))
        {
            if (!firebase.IsConfigured) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<PushNotificationService>()
                    .SendNewOrderAsync(orderId, stoppingToken);
            }
            // An HttpClient timeout is also an OperationCanceledException; only shutdown may end the loop.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Notifikationen om ordre {OrderId} kunne ikke sendes.", orderId);
            }
        }
    }
}
