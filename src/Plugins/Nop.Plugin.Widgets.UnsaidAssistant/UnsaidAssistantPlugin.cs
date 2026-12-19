using Nop.Core.Domain.Cms;
using Nop.Plugin.Widgets.UnsaidAssistant.Components;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.UnsaidAssistant;

/// <summary>Widget plugin: puts the chat bubble at the end of every storefront page</summary>
public class UnsaidAssistantPlugin : BasePlugin, IWidgetPlugin
{
    private readonly ILocalizationService _localizationService;
    private readonly INopUrlHelper _nopUrlHelper;
    private readonly ISettingService _settingService;
    private readonly WidgetSettings _widgetSettings;

    public UnsaidAssistantPlugin(ILocalizationService localizationService, INopUrlHelper nopUrlHelper,
        ISettingService settingService, WidgetSettings widgetSettings)
    {
        _localizationService = localizationService;
        _nopUrlHelper = nopUrlHelper;
        _settingService = settingService;
        _widgetSettings = widgetSettings;
    }

    public Task<IList<string>> GetWidgetZonesAsync() =>
        Task.FromResult<IList<string>>(new List<string> { PublicWidgetZones.BodyEndHtmlTagBefore });

    public override string GetConfigurationPageUrl() =>
        _nopUrlHelper.RouteUrl(UnsaidAssistantDefaults.ConfigurationRouteName);

    public Type GetWidgetViewComponent(string widgetZone) => typeof(UnsaidAssistantViewComponent);

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new UnsaidAssistantSettings
        {
            Enabled = true,
            AssistantName = "UNSAID Assistant",
            AiEnabled = true,
            PrimaryModel = UnsaidAssistantDefaults.PrimaryModel,
            FallbackModel = UnsaidAssistantDefaults.FallbackModel,
            TimeoutSeconds = 15,
            MaxMessagesPerMinute = 6,
            MaxMessagesPerDay = 60
        });

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(UnsaidAssistantDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(UnsaidAssistantDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await AddResourcesAsync();

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<UnsaidAssistantSettings>();
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(UnsaidAssistantDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(UnsaidAssistantDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Widgets.UnsaidAssistant");
        await base.UninstallAsync();
    }

    /// <summary>Runs when plugin.json's version is raised (1.0.0 Claude → 1.1.0 Groq)</summary>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        var settings = await _settingService.LoadSettingAsync<UnsaidAssistantSettings>();
        if (string.IsNullOrWhiteSpace(settings.PrimaryModel)) settings.PrimaryModel = UnsaidAssistantDefaults.PrimaryModel;
        if (string.IsNullOrWhiteSpace(settings.FallbackModel)) settings.FallbackModel = UnsaidAssistantDefaults.FallbackModel;
        if (settings.TimeoutSeconds <= 0) settings.TimeoutSeconds = 15;
        if (settings.MaxMessagesPerMinute <= 0) settings.MaxMessagesPerMinute = 6;
        if (settings.MaxMessagesPerDay <= 0) settings.MaxMessagesPerDay = 60;
        settings.AiEnabled = true;
        await _settingService.SaveSettingAsync(settings);

        // remove the old Claude settings
        foreach (var name in new[] { "unsaidassistantsettings.claudeapikey", "unsaidassistantsettings.claudemodel" })
        {
            var old = await _settingService.GetSettingAsync(name);
            if (old != null) await _settingService.DeleteSettingAsync(old);
        }
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Widgets.UnsaidAssistant.Claude");
        await AddResourcesAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    private Task AddResourcesAsync() => _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
    {
        ["Plugins.Widgets.UnsaidAssistant.Enabled"] = "Show chat on storefront",
        ["Plugins.Widgets.UnsaidAssistant.Enabled.Hint"] = "Shows the assistant button in the corner of every store page.",
        ["Plugins.Widgets.UnsaidAssistant.AssistantName"] = "Assistant name",
        ["Plugins.Widgets.UnsaidAssistant.AssistantName.Hint"] = "Title shown at the top of the chat window.",
        ["Plugins.Widgets.UnsaidAssistant.AiEnabled"] = "Use Groq AI",
        ["Plugins.Widgets.UnsaidAssistant.AiEnabled.Hint"] = "When off (or when no API key is found) the assistant uses its built-in offline answers.",
        ["Plugins.Widgets.UnsaidAssistant.PrimaryModel"] = "Primary model",
        ["Plugins.Widgets.UnsaidAssistant.PrimaryModel.Hint"] = "Groq model tried first.",
        ["Plugins.Widgets.UnsaidAssistant.FallbackModel"] = "Fallback model",
        ["Plugins.Widgets.UnsaidAssistant.FallbackModel.Hint"] = "Groq model used when the primary is busy, rate-limited or slow.",
        ["Plugins.Widgets.UnsaidAssistant.TimeoutSeconds"] = "Timeout per model (seconds)",
        ["Plugins.Widgets.UnsaidAssistant.TimeoutSeconds.Hint"] = "How long to wait for one model before trying the next.",
        ["Plugins.Widgets.UnsaidAssistant.MaxMessagesPerMinute"] = "Messages per shopper per minute",
        ["Plugins.Widgets.UnsaidAssistant.MaxMessagesPerMinute.Hint"] = "Protects your free Groq quota.",
        ["Plugins.Widgets.UnsaidAssistant.MaxMessagesPerDay"] = "Messages per shopper per day",
        ["Plugins.Widgets.UnsaidAssistant.MaxMessagesPerDay.Hint"] = "Protects your free Groq quota."
    });

    public bool HideInWidgetList => false;
}
