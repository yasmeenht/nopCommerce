using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(name: UnsaidAssistantDefaults.ConfigurationRouteName,
            pattern: "Admin/UnsaidAssistant/Configure",
            defaults: new { controller = "UnsaidAssistantAdmin", action = "Configure", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(name: UnsaidAssistantDefaults.AskRouteName,
            pattern: "unsaid-assistant/ask",
            defaults: new { controller = "UnsaidAssistant", action = "Ask" });
    }

    public int Priority => 0;
}
