using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.CliQ.Components;
using Nop.Plugin.Payments.CliQ.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;

namespace Nop.Plugin.Payments.CliQ;

/// <summary>
/// CliQ payment method backed by the JoPACC sandbox (test only, no real money moves)
/// </summary>
public class CliQPaymentProcessor : BasePlugin, IPaymentMethod
{
    private const string ALIAS_KEY = "CliQ alias / mobile";

    private readonly CliQPaymentSettings _settings;
    private readonly JoPaccClient _joPaccClient;
    private readonly ILocalizationService _localizationService;
    private readonly ILogger _logger;
    private readonly ISettingService _settingService;

    public CliQPaymentProcessor(CliQPaymentSettings settings,
        JoPaccClient joPaccClient,
        ILocalizationService localizationService,
        ILogger logger,
        ISettingService settingService)
    {
        _settings = settings;
        _joPaccClient = joPaccClient;
        _localizationService = localizationService;
        _logger = logger;
        _settingService = settingService;
    }

    public async Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest request)
    {
        var alias = request.CustomValues.TryGetValue(ALIAS_KEY, out var cv) ? cv.Value : string.Empty;
        var endToEnd = "NOP-" + request.OrderGuid.ToString("N");

        try
        {
            var (messageId, instructionId, status) = await _joPaccClient.InitiateAsync(
                _settings, request.OrderTotal, endToEnd, $"Order {request.OrderGuid} - CliQ {alias}");

            return new ProcessPaymentResult
            {
                NewPaymentStatus = PaymentStatus.Paid,
                CaptureTransactionId = messageId ?? endToEnd,
                CaptureTransactionResult = $"JoPACC sandbox: {status ?? "Accepted"} (instruction {instructionId ?? "-"})"
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            await _logger.WarningAsync($"CliQ: JoPACC sandbox call failed for order {request.OrderGuid}", ex);

            if (!_settings.SimulateWhenSandboxUnavailable)
                return new ProcessPaymentResult { Errors = ["CliQ payment could not be sent right now. Please try again or choose another payment method."] };

            return new ProcessPaymentResult
            {
                NewPaymentStatus = PaymentStatus.Paid,
                CaptureTransactionId = endToEnd,
                CaptureTransactionResult = "Simulated CliQ payment (JoPACC sandbox unreachable)"
            };
        }
    }

    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        var errors = new List<string>();
        var alias = form["CliqAlias"].ToString().Trim();

        if (string.IsNullOrEmpty(alias))
            errors.Add("Please enter your CliQ alias or mobile number.");
        else if (alias.Length is < 3 or > 50)
            errors.Add("CliQ alias must be between 3 and 50 characters.");

        return Task.FromResult<IList<string>>(errors);
    }

    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
    {
        var request = new ProcessPaymentRequest();
        request.CustomValues[ALIAS_KEY] = form["CliqAlias"].ToString().Trim();
        return Task.FromResult(request);
    }

    public Type GetPublicViewComponent() => typeof(CliQViewComponent);

    public Task<string> GetPaymentMethodDescriptionAsync()
        => Task.FromResult("Pay instantly with CliQ (test mode – no real money)");

    public Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest) => Task.CompletedTask;

    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart) => Task.FromResult(false);

    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart) => Task.FromResult(0m);

    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
        => Task.FromResult(new CapturePaymentResult { Errors = ["Capture method not supported"] });

    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
        => Task.FromResult(new RefundPaymentResult { Errors = ["Refund method not supported"] });

    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
        => Task.FromResult(new VoidPaymentResult { Errors = ["Void method not supported"] });

    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
        => Task.FromResult(new ProcessPaymentResult { Errors = ["Recurring payment not supported"] });

    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
        => Task.FromResult(new CancelRecurringPaymentResult { Errors = ["Recurring payment not supported"] });

    public Task<bool> CanRePostProcessPaymentAsync(Order order) => Task.FromResult(false);

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new CliQPaymentSettings
        {
            BaseUrl = "https://jpcjofsdev.apigw-az-eu.webmethods.io",
            InitiationPath = "/gateway/RFC%20-%20Payment%20Initiation%20Services%20%28PIS%29/v0.4.3/PIS/initiation",
            Currency = "JOD",
            SimulateWhenSandboxUnavailable = true
        });

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<CliQPaymentSettings>();
        await base.UninstallAsync();
    }

    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Standard;
    public bool SkipPaymentInfo => false;
}
