using Nop.Core.Configuration;

namespace Nop.Plugin.Payments.CliQ;

/// <summary>
/// CliQ (JoPACC sandbox) settings
/// </summary>
public class CliQPaymentSettings : ISettings
{
    public string BaseUrl { get; set; }

    public string InitiationPath { get; set; }

    /// <summary>
    /// Currency code sent to JoPACC
    /// </summary>
    public string Currency { get; set; }

    /// <summary>
    /// When the sandbox can't be reached, still accept the order as a simulated test payment
    /// </summary>
    public bool SimulateWhenSandboxUnavailable { get; set; }
}
