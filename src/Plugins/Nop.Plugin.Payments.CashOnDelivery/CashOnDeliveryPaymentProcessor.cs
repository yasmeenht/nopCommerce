using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.CashOnDelivery;

/// <summary>
/// Cash on delivery: order is placed with payment pending until the courier collects cash
/// </summary>
public class CashOnDeliveryPaymentProcessor : BasePlugin, IPaymentMethod
{
    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest request)
        => Task.FromResult(new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Pending });

    public Task<string> GetPaymentMethodDescriptionAsync()
        => Task.FromResult("Pay in cash when your order arrives");

    public Type GetPublicViewComponent() => typeof(CashOnDeliveryViewComponent);

    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form) => Task.FromResult<IList<string>>(new List<string>());

    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form) => Task.FromResult(new ProcessPaymentRequest());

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

    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Standard;
    public bool SkipPaymentInfo => false;
}

public class CashOnDeliveryViewComponent : NopViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
        => await ViewAsync("~/Plugins/Payments.CashOnDelivery/Views/PaymentInfo.cshtml");
}
