using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Payments.CliQ.Models;
using Nop.Services.Catalog;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.CliQ.Components;

public class CliQViewComponent : NopViewComponent
{
    private readonly IOrderTotalCalculationService _orderTotalCalculationService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;

    public CliQViewComponent(IOrderTotalCalculationService orderTotalCalculationService,
        IPriceFormatter priceFormatter,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _orderTotalCalculationService = orderTotalCalculationService;
        _priceFormatter = priceFormatter;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var (total, _, _, _, _, _) = await _orderTotalCalculationService.GetShoppingCartTotalAsync(cart);

        var model = new PaymentInfoModel
        {
            OrderTotal = total.HasValue ? await _priceFormatter.FormatPriceAsync(total.Value) : string.Empty,
            CliqAlias = Request.HasFormContentType ? Request.Form["CliqAlias"].ToString() : string.Empty
        };

        return await ViewAsync("~/Plugins/Payments.CliQ/Views/PaymentInfo.cshtml", model);
    }
}
