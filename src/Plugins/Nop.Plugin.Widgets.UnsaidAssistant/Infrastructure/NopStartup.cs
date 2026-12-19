using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Widgets.UnsaidAssistant.Services;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Infrastructure;

/// <summary>Registers the assistant's services with nopCommerce</summary>
public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<StoreKnowledge>();
        services.AddScoped<GroqClient>();
        services.AddScoped<AssistantService>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }

    public int Order => 3000;
}
