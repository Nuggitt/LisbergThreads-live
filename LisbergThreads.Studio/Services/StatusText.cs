using LisbergThreads.Contracts.Orders;

namespace LisbergThreads.Studio.Services;

// Danish names for the shared status constants. The values sent to the API are unchanged.
public static class StatusText
{
    public static string Order(string? status) => status switch
    {
        OrderStatuses.Placed => "Ny",
        OrderStatuses.Confirmed => "Bekræftet",
        OrderStatuses.Shipped => "Afsendt",
        OrderStatuses.Completed => "Gennemført",
        _ => status ?? string.Empty
    };

    public static Color OrderColor(string? status) => Color.FromArgb(status switch
    {
        OrderStatuses.Placed => "#FFF3CD",
        OrderStatuses.Confirmed => "#CFE2FF",
        OrderStatuses.Shipped => "#E2D9F3",
        OrderStatuses.Completed => "#D1E7DD",
        _ => "#E2E3E5"
    });

    public static string Payment(string? status) => status switch
    {
        PaymentStatuses.Pending => "Afventer betaling",
        PaymentStatuses.Test => "Testordre",
        PaymentStatuses.Reserved => "Beløb reserveret",
        PaymentStatuses.Paid => "Betalt",
        _ => status ?? string.Empty
    };

    // The valid order flow: Placed -> Confirmed -> Shipped -> Completed. The API enforces it.
    public static string? NextStatus(string? status) => status switch
    {
        OrderStatuses.Placed => OrderStatuses.Confirmed,
        OrderStatuses.Confirmed => OrderStatuses.Shipped,
        OrderStatuses.Shipped => OrderStatuses.Completed,
        _ => null
    };

    public static string NextStepAction(string? status) => status switch
    {
        OrderStatuses.Placed => "Bekræft ordren",
        OrderStatuses.Confirmed => "Markér som afsendt",
        OrderStatuses.Shipped => "Markér som gennemført",
        _ => string.Empty
    };
}
