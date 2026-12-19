using Nop.Core.Configuration;

namespace Nop.Plugin.Widgets.UnsaidAssistant;

/// <summary>Settings of the UNSAID assistant (stored in the Setting table). The Groq API key is NOT stored here – see GroqClient.</summary>
public class UnsaidAssistantSettings : ISettings
{
    public bool Enabled { get; set; }
    public string AssistantName { get; set; }

    /// <summary>Use Groq AI when the API key is present (otherwise offline answers only)</summary>
    public bool AiEnabled { get; set; } = true;
    public string PrimaryModel { get; set; } = UnsaidAssistantDefaults.PrimaryModel;
    public string FallbackModel { get; set; } = UnsaidAssistantDefaults.FallbackModel;
    public int TimeoutSeconds { get; set; } = 15;
    public int MaxMessagesPerMinute { get; set; } = 6;
    public int MaxMessagesPerDay { get; set; } = 60;
}
