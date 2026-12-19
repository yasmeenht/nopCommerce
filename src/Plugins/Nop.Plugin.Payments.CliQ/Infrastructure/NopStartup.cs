using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Payments.CliQ.Services;

namespace Nop.Plugin.Payments.CliQ.Infrastructure;

public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<JoPaccClient>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }

    public int Order => 3000;
}
