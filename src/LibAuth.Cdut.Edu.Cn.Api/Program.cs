using LibAuth.Cdut.Edu.Cn.Api;
using LibAuth.Cdut.Edu.Cn.Api.Errors;
using LibAuth.Cdut.Edu.Cn.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using LibAuth.Cdut.Edu.Cn.Application;
using LibAuth.Cdut.Edu.Cn.Application.Security;
using LibAuth.Cdut.Edu.Cn.Infrastructure;
using Scalar.AspNetCore;
using System.Text.Encodings.Web;

// ============================================================================
// WebApi 启动入口（组合根）
// 负责注册各层依赖、配置中间件管道、映射端点。
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// --- 基础 WebApi 服务 ---
builder.Services.AddControllers()
    // 中文原文输出，避免默认编码器将中文转为 \uXXXX。
    .AddJsonOptions(options => options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
// 模型绑定失败（如空 body / 非法 JSON）也按路径输出统一格式，而非框架默认 ProblemDetails。
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var error = new ErrorResponse(StatusCodes.Status400BadRequest, StatusCodes.Status400BadRequest, "参数不足或参数异常");
        return new JsonResult(ErrorResponseWriter.BuildBody(context.HttpContext.Request.Path, error))
        {
            StatusCode = error.StatusCode
        };
    };
});
// OpenAPI 文档与 Scalar 交互界面。
builder.Services.AddOpenApi();
// 注册异常处理器责任链（Validation/Domain/LibspApiException -> 对应 Handler）。
builder.Services.AddApiErrorHandling();
// 绑定 IP 白名单配置（策略键为控制器名或 控制器名/Action名）。
builder.Services.Configure<IpWhitelistOptions>(builder.Configuration.GetSection(IpWhitelistOptions.SectionName));

// --- 按 DDD 分层组合依赖 ---
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// 仅在开发环境暴露 OpenAPI 文档（/openapi/v1.json）与 Scalar UI（/scalar/v1）。
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// --- 请求管道 ---
// 异常处理中间件放在最前面，确保后续任意环节抛出的已注册异常都能转为统一 JSON。
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthorization();

// 根路径返回服务器当前时间，便于快速确认服务是否存活。
app.MapGet("/", () =>
    Results.Text(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"), "text/plain; charset=utf-8"));

// 健康检查端点。
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapControllers();

app.Run();
