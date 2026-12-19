using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.AssistantName")]
    public string AssistantName { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.AiEnabled")]
    public bool AiEnabled { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.PrimaryModel")]
    public string PrimaryModel { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.FallbackModel")]
    public string FallbackModel { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.TimeoutSeconds")]
    public int TimeoutSeconds { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.MaxMessagesPerMinute")]
    public int MaxMessagesPerMinute { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.UnsaidAssistant.MaxMessagesPerDay")]
    public int MaxMessagesPerDay { get; set; }

    public bool ApiKeyFound { get; set; }
    public string ApiKeyVariable { get; set; }
}

public record AskRequest
{
    public string Message { get; set; }
    public List<ChatTurn> History { get; set; } = new();
    public List<int> LastProductIds { get; set; } = new();
}

public record ChatTurn
{
    public string Role { get; set; }
    public string Text { get; set; }
}
