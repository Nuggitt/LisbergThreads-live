using System.ComponentModel.DataAnnotations;

namespace LisbergThreads.Contracts.Notifications;

public static class PushDeviceRules
{
    // Fits the unique SQL Server index on PushDevices.Token (900-byte key limit).
    public const int TokenMaxLength = 400;
}

public sealed record PushDeviceDto(
    [Required, StringLength(PushDeviceRules.TokenMaxLength)] string Token
);
