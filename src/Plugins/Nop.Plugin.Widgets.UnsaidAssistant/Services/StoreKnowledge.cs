using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Topics;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Services;

/// <summary>A product as the assistant sees it (compact, no private data)</summary>
public class CatalogItem
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string PriceText { get; set; }
    public List<string> Categories { get; set; } = new();
    public string Description { get; set; }
    public bool InStock { get; set; }
    public bool Customizable { get; set; }
    public List<string> Options { get; set; } = new();
    public string Url { get; set; }
    public string Image { get; set; }
    public string SearchText { get; set; }
}

/// <summary>Store policies that are the same for every shopper</summary>
public class StorePolicies
{
    public string StoreName { get; set; }
    public List<string> Categories { get; set; } = new();
    public List<string> Shipping { get; set; } = new();
    public string ShippingPage { get; set; }
    public List<string> Payments { get; set; } = new();
    public List<(string En, string Ar)> Discounts { get; set; } = new();
}

/// <summary>
/// Reads live data from nopCommerce services. The catalog is cached for a few minutes
/// so each chat message does not hit the database dozens of times.
/// </summary>
public class StoreKnowledge
{
    private static readonly ConcurrentDictionary<string, (DateTime At, List<CatalogItem> Items, StorePolicies Policies)> _cache = new();
    private static readonly TimeSpan _cacheTime = TimeSpan.FromMinutes(5);

    private readonly ICategoryService _categoryService;
    private readonly ICustomerService _customerService;
    private readonly IDiscountService _discountService;
    private readonly ILocalizationService _localizationService;
    private readonly IOrderService _orderService;
    private readonly IPaymentPluginManager _paymentPluginManager;
    private readonly IPictureService _pictureService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IProductAttributeService _productAttributeService;
    private readonly IProductService _productService;
    private readonly IShippingMethodsService _shippingMethodsService;
    private readonly IStoreContext _storeContext;
    private readonly ITopicService _topicService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IWorkContext _workContext;

    public StoreKnowledge(ICategoryService categoryService,
        ICustomerService customerService,
        IDiscountService discountService,
        ILocalizationService localizationService,
        IOrderService orderService,
        IPaymentPluginManager paymentPluginManager,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IShippingMethodsService shippingMethodsService,
        IStoreContext storeContext,
        ITopicService topicService,
        IUrlRecordService urlRecordService,
        IWorkContext workContext)
    {
        _categoryService = categoryService;
        _customerService = customerService;
        _discountService = discountService;
        _localizationService = localizationService;
        _orderService = orderService;
        _paymentPluginManager = paymentPluginManager;
        _pictureService = pictureService;
        _priceFormatter = priceFormatter;
        _productAttributeService = productAttributeService;
        _productService = productService;
        _shippingMethodsService = shippingMethodsService;
        _storeContext = storeContext;
        _topicService = topicService;
        _urlRecordService = urlRecordService;
        _workContext = workContext;
    }

    public async Task<(List<CatalogItem> Items, StorePolicies Policies)> LoadAsync(IUrlHelper url)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var language = await _workContext.GetWorkingLanguageAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();
        var key = $"{store.Id}-{language.Id}-{currency.Id}";

        if (_cache.TryGetValue(key, out var hit) && DateTime.UtcNow - hit.At < _cacheTime)
            return (hit.Items, hit.Policies);

        var items = new List<CatalogItem>();
        var categoryNames = new Dictionary<int, string>();
        foreach (var c in await _categoryService.GetAllCategoriesAsync(store.Id))
            categoryNames[c.Id] = await _localizationService.GetLocalizedAsync(c, x => x.Name, language.Id);

        foreach (var p in await _productService.SearchProductsAsync(storeId: store.Id, visibleIndividuallyOnly: true, pageSize: 500))
        {
            var cats = (await _categoryService.GetProductCategoriesByProductIdAsync(p.Id))
                .Select(pc => categoryNames.GetValueOrDefault(pc.CategoryId)).Where(n => n != null).Distinct().ToList();

            var options = new List<string>();
            foreach (var m in await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(p.Id))
            {
                var attr = await _productAttributeService.GetProductAttributeByIdAsync(m.ProductAttributeId);
                if (attr != null) options.Add(await _localizationService.GetLocalizedAsync(attr, x => x.Name, language.Id));
            }

            var name = await _localizationService.GetLocalizedAsync(p, x => x.Name, language.Id);
            var shortDesc = StripHtml(await _localizationService.GetLocalizedAsync(p, x => x.ShortDescription, language.Id));
            var fullDesc = StripHtml(await _localizationService.GetLocalizedAsync(p, x => x.FullDescription, language.Id));
            var description = Truncate(string.IsNullOrEmpty(fullDesc) || fullDesc.Length < shortDesc.Length ? shortDesc : shortDesc + " " + fullDesc, 260);
            var picture = (await _pictureService.GetPicturesByProductIdAsync(p.Id, 1)).FirstOrDefault();
            var seName = await _urlRecordService.GetSeNameAsync(p, language.Id);
            var inStock = p.ManageInventoryMethod != ManageInventoryMethod.ManageStock || await _productService.GetTotalStockQuantityAsync(p) > 0;
            var customizable = options.Contains("Cake lettering") || options.Contains("Custom Text");

            items.Add(new CatalogItem
            {
                Id = p.Id,
                Name = name,
                Price = p.Price,
                PriceText = p.CallForPrice ? "Call for price" : await _priceFormatter.FormatPriceAsync(p.Price),
                Categories = cats,
                Description = description,
                InStock = inStock,
                Customizable = customizable,
                Options = options,
                Url = url.RouteUrl("ProductDetails", new { SeName = seName }) ?? "/" + seName,
                Image = picture == null ? null : (await _pictureService.GetPictureUrlAsync(picture, 240)).Url,
                SearchText = Lexicon.Normalize($"{name} {shortDesc} {fullDesc} {string.Join(' ', cats)}")
            });
        }

        var policies = new StorePolicies { StoreName = store.Name };
        foreach (var c in (await _categoryService.GetAllCategoriesAsync(store.Id)).Where(c => c.ParentCategoryId == 0))
            policies.Categories.Add(categoryNames[c.Id]);

        foreach (var s in await _shippingMethodsService.GetAllShippingMethodsAsync())
        {
            var n = await _localizationService.GetLocalizedAsync(s, x => x.Name, language.Id);
            var d = StripHtml(await _localizationService.GetLocalizedAsync(s, x => x.Description, language.Id));
            policies.Shipping.Add(string.IsNullOrWhiteSpace(d) ? n : $"{n}: {d}");
        }
        var topic = await _topicService.GetTopicBySystemNameAsync("ShippingInfo", store.Id);
        if (topic != null)
        {
            var body = StripHtml(await _localizationService.GetLocalizedAsync(topic, x => x.Body, language.Id));
            if (!body.Contains("Put your", StringComparison.OrdinalIgnoreCase)) // skip nopCommerce placeholder text
                policies.ShippingPage = Truncate(body, 400);
        }

        var customer = await _workContext.GetCurrentCustomerAsync();
        foreach (var pm in await _paymentPluginManager.LoadActivePluginsAsync(customer, store.Id))
            policies.Payments.Add(await _localizationService.GetLocalizedFriendlyNameAsync(pm, language.Id));

        foreach (var d in (await _discountService.GetAllDiscountsAsync(isActive: true))
                     .Where(d => (!d.StartDateUtc.HasValue || d.StartDateUtc <= DateTime.UtcNow) && (!d.EndDateUtc.HasValue || d.EndDateUtc >= DateTime.UtcNow)).Take(8))
        {
            var amount = d.UsePercentage ? $"{d.DiscountPercentage:0.##}%" : await _priceFormatter.FormatPriceAsync(d.DiscountAmount);
            // coupon codes are deliberately never included
            policies.Discounts.Add(($"{d.Name} ({amount}{(d.RequiresCouponCode ? ", needs a coupon code" : "")})",
                                    $"{d.Name} ({amount}{(d.RequiresCouponCode ? "، يتطلب رمز كوبون" : "")})"));
        }

        _cache[key] = (DateTime.UtcNow, items, policies);
        return (items, policies);
    }

    /// <summary>
    /// Orders of the CURRENT logged-in shopper only (looked up by the server-side identity, never by anything the browser sends).
    /// Only order number, date, statuses and total – no names, addresses or emails.
    /// </summary>
    public async Task<(bool IsRegistered, List<string> Orders)> GetMyOrdersAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (!await _customerService.IsRegisteredAsync(customer))
            return (false, new List<string>());

        var store = await _storeContext.GetCurrentStoreAsync();
        var list = new List<string>();
        foreach (var o in await _orderService.SearchOrdersAsync(storeId: store.Id, customerId: customer.Id, pageSize: 5))
            list.Add($"Order #{o.CustomOrderNumber} ({o.CreatedOnUtc:yyyy-MM-dd}): order {o.OrderStatus}, payment {o.PaymentStatus}, delivery {o.ShippingStatus}, total {await _priceFormatter.FormatPriceAsync(o.OrderTotal)}");
        return (true, list);
    }

    public static string StripHtml(string html) =>
        string.IsNullOrEmpty(html) ? string.Empty : Regex.Replace(System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")), @"\s+", " ").Trim();

    public static string Truncate(string s, int max) => string.IsNullOrEmpty(s) || s.Length <= max ? s ?? string.Empty : s[..max].TrimEnd() + "…";
}
