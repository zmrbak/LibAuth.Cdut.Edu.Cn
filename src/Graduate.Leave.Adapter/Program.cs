using Graduate.Leave.Adapter;
using Graduate.Leave.Adapter.Http;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAdapterServices(builder.Configuration);

var app = builder.Build();

// 仅在开发环境暴露 OpenAPI 文档（/openapi/v1.json）与 Scalar UI（/scalar/v1），与主 Api 一致。
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// 根路径返回服务器当前时间，便于快速确认服务是否存活，与主 Api 一致。
app.MapGet("/", () =>
    Results.Text(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"), "text/plain; charset=utf-8"));

// 记录 /GetLibUsersLX.asmx 的入站请求参数与响应（最外层，包含白名单拒绝的响应）。
app.UseMiddleware<InboundTrafficLoggingMiddleware>();

app.MapControllers();
app.Run();
