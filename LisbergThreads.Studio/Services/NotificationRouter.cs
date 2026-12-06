namespace LisbergThreads.Studio.Services;

// Hands an order from a tapped notification to the UI. The order is kept until the shell can show it,
// e.g. after the app has started or Ester has signed in.
public static class NotificationRouter
{
    private static Guid? _pendingOrderId;

    public static event EventHandler? OrderRequested;

    public static void RequestOrder(Guid orderId)
    {
        _pendingOrderId = orderId;
        OrderRequested?.Invoke(null, EventArgs.Empty);
    }

    public static Guid? TakePendingOrder()
    {
        var orderId = _pendingOrderId;
        _pendingOrderId = null;
        return orderId;
    }
}
