namespace Nop.Plugin.Payments.CliQ.Models;

public record PaymentInfoModel
{
    public string OrderTotal { get; init; }

    public string CliqAlias { get; init; }
}
