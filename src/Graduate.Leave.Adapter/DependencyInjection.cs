using System.Text.Encodings.Web;
using Graduate.Leave.Adapter.Configuration;
using Graduate.Leave.Adapter.Http;
using Graduate.Leave.Adapter.Security;
using Graduate.Leave.Adapter.Services;

namespace Graduate.Leave.Adapter;

/// <summary>离校适配器服务注册扩展，按职责分组，供 <c>Program.cs</c> 组合根调用。</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddAdapterServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAdapterOptions(configuration);
        services.AddAdapterSecurity();
        services.AddAdapterHttp();
        services.AddAdapterApplication();
        services.AddAdapterWeb();
        return services;
    }

    private static IServiceCollection AddAdapterOptions(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LeaveAdapterOptions>(configuration.GetSection(LeaveAdapterOptions.SectionName));
        services.Configure<IpWhitelistOptions>(configuration.GetSection(IpWhitelistOptions.SectionName));
        return services;
    }

    private static IServiceCollection AddAdapterSecurity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<IIpWhitelistPolicyProvider, IpWhitelistPolicyProvider>();
        services.AddSingleton<IClientIpResolver, HttpContextClientIpResolver>();
        return services;
    }

    private static IServiceCollection AddAdapterHttp(this IServiceCollection services)
    {
        services.AddHttpClient<IGraduationDownstream, GraduationDownstream>(
            client => client.Timeout = TimeSpan.FromSeconds(30))
            .AddHttpMessageHandler<HttpTrafficLoggingHandler>();
        services.AddTransient<HttpTrafficLoggingHandler>();
        return services;
    }

    private static IServiceCollection AddAdapterApplication(this IServiceCollection services)
    {
        services.AddSingleton<AdapterRequestValidator>();
        services.AddScoped<LeaveAdapterService>();
        return services;
    }

    private static IServiceCollection AddAdapterWeb(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
        services.AddOpenApi();
        return services;
    }
}
