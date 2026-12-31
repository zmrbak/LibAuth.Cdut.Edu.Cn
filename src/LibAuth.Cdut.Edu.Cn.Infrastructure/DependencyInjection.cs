using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LibAuth.Cdut.Edu.Cn.Application.CdutCas;
using LibAuth.Cdut.Edu.Cn.Application.XiJia;
using LibAuth.Cdut.Edu.Cn.Domain.XiJia;
using LibAuth.Cdut.Edu.Cn.Application.Readers;
using LibAuth.Cdut.Edu.Cn.Application.YunTu;
using LibAuth.Cdut.Edu.Cn.Domain.CdutCas;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Http;
using LibAuth.Cdut.Edu.Cn.Infrastructure.CdutCas;
using LibAuth.Cdut.Edu.Cn.Infrastructure.XiJia;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Authentication;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Caching;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Http;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Libsp.Readers;
using LibAuth.Cdut.Edu.Cn.Application.Graduation;
using LibAuth.Cdut.Edu.Cn.Domain.Graduation;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Graduation;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Configuration;
using LibAuth.Cdut.Edu.Cn.Infrastructure.Thesis.Http;
using LibAuth.Cdut.Edu.Cn.Infrastructure.YunTu.Gateways;

namespace LibAuth.Cdut.Edu.Cn.Infrastructure;

/// <summary>
/// 基础设施层依赖注入入口。
/// 注册 HttpClient、LSP 配置/认证/HTTP/网关，以及云图缓存与网关装饰器。
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// 注册基础设施层组件。
    /// 由 Api 层 <c>Program.cs</c> 调用并传入配置对象。
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // 全局共享一个 HttpClient，超时 30 秒；LSP OAuth 与业务 API 共用。
        services.AddSingleton(sp => new HttpClient(
            new HttpTrafficLoggingHandler(sp.GetRequiredService<ILogger<HttpTrafficLoggingHandler>>())
            {
                InnerHandler = new HttpClientHandler()
            })
        {
            Timeout = TimeSpan.FromSeconds(30)
        });
        // LSP 响应缓存所需的进程内内存缓存（全应用共享）。
        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);

        AddLibspProxy(services, configuration);
        AddYunTuProxy(services);
        AddGraduation(services);
        AddThesis(services, configuration);
        AddCdutCas(services, configuration);
        AddXiJia(services, configuration);

        return services;
    }

    private static void AddLibspProxy(IServiceCollection services, IConfiguration configuration)
    {
        // 将 appsettings 的 OpenLibspCn 节点绑定到 LibspOptions。
        services.Configure<LibspOptions>(configuration.GetSection(LibspOptions.SectionName));

        AddLibspAuthentication(services);
        AddLibspApiClient(services);
        AddLibspGateways(services);
    }

    private static void AddLibspAuthentication(IServiceCollection services)
    {
        // 认证相关组件均为单例，使 token 内存缓存在进程内共享。
        services.AddSingleton<LibspTokenResponseParser>();
        services.AddSingleton<LibspTokenStore>();
        services.AddSingleton(sp => new LibspOAuthClient(
            sp.GetRequiredService<HttpClient>(),
            sp.GetRequiredService<IOptions<LibspOptions>>(),
            sp.GetRequiredService<LibspTokenResponseParser>()));
        services.AddSingleton(sp => new LibspTokenProvider(
            sp.GetRequiredService<LibspOAuthClient>(),
            sp.GetRequiredService<LibspTokenStore>()));
    }

    private static void AddLibspApiClient(IServiceCollection services)
    {
        services.AddSingleton<LibspApiResponseParser>();
        services.AddSingleton<LibspResponseCache>();
        services.AddSingleton<IReaderCacheInvalidator, LibspReaderCacheInvalidator>();
        services.AddSingleton(sp => new LibspApiClient(
            sp.GetRequiredService<HttpClient>(),
            sp.GetRequiredService<LibspTokenProvider>(),
            sp.GetRequiredService<IOptions<LibspOptions>>(),
            sp.GetRequiredService<LibspApiResponseParser>(),
            sp.GetRequiredService<LibspResponseCache>()));
    }

    private static void AddLibspGateways(IServiceCollection services)
    {
        services.AddSingleton<IReaderInfoGateway, LibspReaderInfoGateway>();
        services.AddSingleton<IUserLoanDetailGateway, LibspUserLoanDetailGateway>();
        services.AddSingleton<IReaderLogoffGateway, LibspReaderLogoffGateway>();
        services.AddSingleton<IReaderExtendFieldGateway, LibspReaderExtendFieldGateway>();
    }

    private static void AddYunTuProxy(IServiceCollection services)
    {
        // 缓存已统一下沉至 LibspApiClient 出口，云图网关直接实现 IYunTuGateway。
        services.AddSingleton<IYunTuGateway, YunTuReaderInfoGateway>();
    }

    private static void AddGraduation(IServiceCollection services)
    {
        services.AddSingleton<IGraduationReaderRepository, PlaceholderGraduationReaderRepository>();
    }

    private static void AddThesis(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ThesisOptions>(configuration.GetSection(ThesisOptions.SectionName));
        // 论文系统为内网自签名 HTTPS，单独构造 HttpClient（不注册进容器），避免影响 LSP 共享客户端。
        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<ThesisOptions>>().Value;
            var handler = new HttpClientHandler();
            if (options.IgnoreCertificateErrors)
            {
                handler.ServerCertificateCustomValidationCallback =
                    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
            }

            var httpClient = new HttpClient(
                new HttpTrafficLoggingHandler(sp.GetRequiredService<ILogger<HttpTrafficLoggingHandler>>())
                {
                    InnerHandler = handler
                })
            {
                Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds > 0 ? options.TimeoutSeconds : 10)
            };
            return new ThesisApiClient(
                httpClient,
                sp.GetRequiredService<IOptions<ThesisOptions>>(),
                sp.GetRequiredService<ILogger<ThesisApiClient>>());
        });
        services.AddSingleton<IThesisInfoGateway, ThesisInfoGateway>();
        services.AddSingleton<IThesisSubmissionGateway, ThesisSubmissionGateway>();
    }

    private static void AddCdutCas(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient();
        services.AddSingleton(CasSettingsProvider.ForCas(configuration));
        services.AddSingleton<CallbackHostPolicy>();
        services.AddSingleton<ICasGateway, CasGateway>();
        services.AddSingleton<ICasAuthorizationStateStore, InMemoryCasAuthorizationStateStore>();
        services.AddScoped<CasAuthApplicationService>();
    }

    private static void AddXiJia(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(XiJiaSettingsProvider.ForXiJia(configuration));
        services.AddSingleton<IXiJiaGateway, XiJiaGateway>();
        services.AddSingleton<IXiJiaTokenProvider, XiJiaTokenProvider>();
    }
}
