using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Widgets.UnsaidAssistant.Models;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class UnsaidAssistantAdminController : BasePluginController
{
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;

    public UnsaidAssistantAdminController(ILocalizationService localizationService,
        INotificationService notificationService, ISettingService settingService)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure()
    {
        var s = await _settingService.LoadSettingAsync<UnsaidAssistantSettings>();
        var model = new ConfigurationModel
        {
            Enabled = s.Enabled,
            AssistantName = s.AssistantName,
            AiEnabled = s.AiEnabled,
            PrimaryModel = s.PrimaryModel,
            FallbackModel = s.FallbackModel,
            TimeoutSeconds = s.TimeoutSeconds,
            MaxMessagesPerMinute = s.MaxMessagesPerMinute,
            MaxMessagesPerDay = s.MaxMessagesPerDay,
            ApiKeyFound = Services.GroqClient.HasApiKey,          // only "found / not found" – the key itself is never shown
            ApiKeyVariable = Services.GroqClient.ApiKeyVariable
        };
        return View("~/Plugins/Widgets.UnsaidAssistant/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var s = await _settingService.LoadSettingAsync<UnsaidAssistantSettings>();
        s.Enabled = model.Enabled;
        s.AssistantName = model.AssistantName?.Trim();
        s.AiEnabled = model.AiEnabled;
        s.PrimaryModel = string.IsNullOrWhiteSpace(model.PrimaryModel) ? UnsaidAssistantDefaults.PrimaryModel : model.PrimaryModel.Trim();
        s.FallbackModel = string.IsNullOrWhiteSpace(model.FallbackModel) ? UnsaidAssistantDefaults.FallbackModel : model.FallbackModel.Trim();
        s.TimeoutSeconds = Math.Clamp(model.TimeoutSeconds, 5, 40);
        s.MaxMessagesPerMinute = Math.Clamp(model.MaxMessagesPerMinute, 1, 60);
        s.MaxMessagesPerDay = Math.Clamp(model.MaxMessagesPerDay, 1, 1000);
        await _settingService.SaveSettingAsync(s);
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return await Configure();
    }
}
