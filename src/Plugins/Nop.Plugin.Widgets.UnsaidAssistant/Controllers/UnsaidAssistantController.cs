using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Widgets.UnsaidAssistant.Models;
using Nop.Plugin.Widgets.UnsaidAssistant.Services;
using Nop.Services.Logging;
using Nop.Web.Framework.Controllers;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Controllers;

/// <summary>
/// Public endpoint the chat window talks to: POST /unsaid-assistant/ask.
/// All the thinking happens in <see cref="AssistantService"/>; this class only checks limits and shapes the JSON.
/// </summary>
[IgnoreAntiforgeryToken]
public class UnsaidAssistantController : BasePluginController
{
    private readonly AssistantService _assistant;
    private readonly ILogger _logger;
    private readonly IWorkContext _workContext;
    private readonly UnsaidAssistantSettings _settings;

    public UnsaidAssistantController(AssistantService assistant, ILogger logger, IWorkContext workContext, UnsaidAssistantSettings settings)
    {
        _assistant = assistant;
        _logger = logger;
        _workContext = workContext;
        _settings = settings;
    }

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AskRequest request)
    {
        if (!_settings.Enabled || string.IsNullOrWhiteSpace(request?.Message))
            return Json(new { reply = "", products = Array.Empty<object>(), suggestions = Array.Empty<string>() });

        var customer = await _workContext.GetCurrentCustomerAsync();
        var who = $"c{customer.Id}|{HttpContext.Connection.RemoteIpAddress}";
        if (!RateLimiter.Allow(who, Math.Max(1, _settings.MaxMessagesPerMinute), Math.Max(1, _settings.MaxMessagesPerDay)))
        {
            var ar = Lexicon.IsArabicScript(request.Message);
            return Json(new
            {
                reply = ar ? "وصلت للحد المسموح من الرسائل مؤقتاً. جرّب كمان شوي 🤍" : "You've sent a lot of messages — please try again in a little while 🤍",
                products = Array.Empty<object>(), suggestions = Array.Empty<string>(), mode = "limited", lang = ar ? "ar" : "en"
            });
        }

        try
        {
            var a = await _assistant.AnswerAsync(request, Url);
            return Json(new
            {
                reply = a.Reply,
                products = a.Products.Select(p => new { id = p.Id, name = p.Name, price = p.PriceText, url = p.Url, image = p.Image }),
                suggestions = a.Suggestions,
                mode = a.Mode,
                lang = a.Lang
            });
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync("UNSAID assistant failed", ex);
            return Json(new { reply = "Sorry, something went wrong. Please try again.", products = Array.Empty<object>(), suggestions = Array.Empty<string>(), mode = "error" });
        }
    }
}
