# LibAuth.Cdut.Edu.Cn

基于 .NET 10 的图书馆认证与数据代理服务，按 DDD 分层组织。包含两个独立 WebApi：

- **`LibAuth.Cdut.Edu.Cn.Api`**：面向校内各业务系统的统一接口层，对接 **LSP 开放平台**、**论文系统**、**一卡通（ XiJia ）** 与 **CAS 单点登录**，提供云图兼容读者信息、毕业离校审核、详细读者信息、一卡通查询等接口。
- **`Graduate.Leave.Adapter`**：面向学校毕业生离校系统的兼容适配器，将旧 `GetLibUsersLX.asmx/GetUserInFoLX` 协议转为主 Api 的 `POST /Graduation`。

---

## 1. 解决方案结构

```text
LibAuth.Cdut.Edu.Cn.slnx
├─ src/
│  ├─ LibAuth.Cdut.Edu.Cn.Domain/          # 领域层：值对象、规则、端口接口
│  ├─ LibAuth.Cdut.Edu.Cn.Application/     # 应用层：MediatR Query/Handler/Validator、DTO、映射、安全策略
│  ├─ LibAuth.Cdut.Edu.Cn.Infrastructure/  # 基础设施层：LSP/论文/一卡通/CAS 网关、OAuth、缓存
│  ├─ LibAuth.Cdut.Edu.Cn.Api/             # 主 WebApi：控制器、异常处理、IP 白名单、Scalar/OpenAPI
│  └─ Graduate.Leave.Adapter/              # 独立 WebApi：学校离校系统协议适配器
└─ tests/
   └─ LibAuth.Cdut.Edu.Cn.Tests/           # xunit.v3 单元测试（覆盖领域、应用、基础设施与 Adapter）
```

主 Api 依赖方向：`Api -> Application / Infrastructure -> Domain`（Application 与 Infrastructure 之间无直接依赖）。`Graduate.Leave.Adapter` 为独立项目，不引用主 Api 分层，仅通过 HTTP 调用下游 `/Graduation`。

技术栈：ASP.NET Core 10、MediatR、AutoMapper、FluentValidation、Scalar.AspNetCore、IMemoryCache；测试使用 xunit.v3 + Microsoft.Testing.Platform。NuGet 版本由根目录 `Directory.Packages.props` 统一管理（Central Package Management）：

| 包 | 版本 | 用途 |
| --- | --- | --- |
| `MediatR` | `15.0.0` | 查询/处理器/管道行为 |
| `AutoMapper` | `17.0.0` | 对象映射 |
| `FluentValidation` | `12.2.0` | 参数校验 |
| `Microsoft.AspNetCore.OpenApi` | `10.0.16` | OpenAPI 文档 |
| `Scalar.AspNetCore` | `3.6.0` | 开发环境 Scalar 文档界面 |
| `xunit.v3` | `4.0.4` | 单元测试框架 |

---

## 2. 快速开始

### 2.1 环境要求

- 开发：.NET SDK 10.0
- 运行：.NET Runtime 10.0 + ASP.NET Core Runtime 10.0（Linux 部署目标 `linux-x64`）

### 2.2 配置

主 Api：`src/LibAuth.Cdut.Edu.Cn.Api/appsettings.json`；Adapter：`src/Graduate.Leave.Adapter/appsettings.json`。

主 Api 主要配置节：

| 配置节 | 说明 |
| --- | --- |
| `OpenLibspCn:BaseUrl` / `ClientId` / `ClientSecret` / `CacheMinutes` | LSP 开放平台地址、OAuth 凭据、缓存分钟数（默认 5，0 禁用） |
| `Thesis:BaseUrl` / `IgnoreCertificateErrors` / `TimeoutSeconds` | 论文系统地址与超时 |
| `CdutCas:RedirectUri` / `LogoutRedirectUri` / `CallBackHost` | CAS 回调地址与主机白名单 |
| `XiJia:AppKey` / `AppSecret` | 一卡通应用凭据 |
| `IpWhitelist` | 控制器级 IP 白名单策略，见第 6 节 |

敏感凭据建议通过环境变量（双下划线表示层级，如 `OpenLibspCn__ClientSecret`、`XiJia__AppSecret`）或 User Secrets 注入，不要提交到仓库。

Adapter 主要配置节：

| 配置节 | 说明 |
| --- | --- |
| `LeaveAdapter:GraduationBaseUrl` | 下游主 Api 基地址（提供 `/Graduation`） |
| `LeaveAdapter:ApiKey` | 学校离校系统请求密钥（对应 `n3`） |
| `IpWhitelist:Policies:GetLibUsersLX` | 来源 IP 白名单规则 |
| `Urls` | 对外 HTTP 监听地址（如 `appsettings.Production.json` 的 `http://0.0.0.0:5003`），由前置容错代理接管，见 4.4 |

### 2.3 启动与测试

```powershell
# 运行主 Api（开发环境默认 http://localhost:5234）
dotnet run --project src/LibAuth.Cdut.Edu.Cn.Api

# 运行 Adapter（独立进程，需与下游 /Graduation 网络可达）
dotnet run --project src/Graduate.Leave.Adapter

# 运行全部测试
dotnet test --solution LibAuth.Cdut.Edu.Cn.slnx
```

Linux 生产发布示例（框架依赖，需目标服务器已安装 ASP.NET Core Runtime 10.0）：

```powershell
dotnet publish src/LibAuth.Cdut.Edu.Cn.Api -c Release -r linux-x64 --self-contained false -o publish
dotnet publish src/Graduate.Leave.Adapter -c Release -r linux-x64 --self-contained false -o publish-adapter
```

> 发布时自动排除 `*.pdb`（由各项目的 `RemovePdbFromPublish` 目标实现）；本地 `build`/`run` 仍正常生成 PDB。

---

## 3. 主 Api 接口

所有业务接口统一返回 `{"code", "msg", "data"}` 结构（`code=0` 正常，非 0 为失败或业务错误码）。中文以原文输出（`UnsafeRelaxedJsonEscaping`）。

### 3.1 公共端点

| 用途 | 路径 | 说明 |
| --- | --- | --- |
| 服务根路径 | `GET /` | 返回服务器当前时间 `yyyy-MM-dd HH:mm:ss zzz`，`text/plain` |
| 健康检查 | `GET /health` | `{"status":"ok"}` |
| OpenAPI JSON | `GET /openapi/v1.json` | 仅 `Development` |
| Scalar 文档界面 | `GET /scalar/v1` | 仅 `Development` |

### 3.2 云图读者信息查询（`YunTuController`）

同时注册两个功能完全相同的路由前缀，按对接方选择：

- `GET /YunTu/v1/JinPan/CardInfo?cardMac=...`（兼容金盘）
- `GET /YunTu/v1/Libsp/CardInfo?cardMac=...`（对接超星/LSP）
- `GET /YunTu/v1/{JinPan|Libsp}/ReaderInfo?readerID=...`

| 参数 | 说明 |
| --- | --- |
| `cardMac` / `readerID` | 卡号或读者编号；卡号会做 8 位十六进制规范化 |
| `useCache` | 默认 `true`；`false` 跳过缓存读取并刷新 |

响应 `data` 含 `status`、`reason`、`readerID`、`cardMac`、`userName`、`gender`、`userClass`、`department`；`status` 按云图协议映射（0 正常、1 注销、2 停用、3 挂失、5 失效、8 其他错误）。详见 `YunTuReaderDto` 与映射器。

### 3.3 LSP 详细读者信息（`ReaderController`，`[IpWhitelist]`）

```http
GET /Reader/2021010085?useCache=true
```

`readerId` 为路径参数，`useCache` 为查询参数（默认 `true`）。按读者账号只读查询 LSP 详细读者信息（含扩展属性、地址、论文信息与时间戳），返回统一 `{"code","msg","data"}`；`data` 顶层含 `readerInfoFetchedAt` 与 `extendFieldsFetchedAt` 便于判断数据新鲜度。

### 3.4 毕业离校审核（`GraduationController`，`[IpWhitelist]`）

```http
POST /Graduation
Content-Type: application/json

{"readerId":"202510130308","name":"张三","mode":"normal","useCache":true}
```

| 字段 | 说明 |
| --- | --- |
| `readerId` / `name` | 读者编号与姓名，必填 |
| `mode` | `normal`（正常离校，须论文「已审核」）或 `withoutThesis`（非正常离校，免论文）；兼容旧值 `"1"`/`"2"` |
| `useCache` | 默认 `true`，透传至 LSP 缓存 |

审核通过时依次写 LSP 扩展字段「注销状态」(id=199) 与调用 `/open/logoff2` 注销读者证，成功后失效该用户缓存；任一步失败即报错返回。响应 `data`（`GraduationCheckDto`）含 `name`、`readerId`、`readerType`、`approved`、`logoffStatus`、`extendFields`。

### 3.5 一卡通查询（`XiJiaController`，`[IpWhitelist]`）

```http
GET /Xijia/Card/CardNumber/{cardNumber}
GET /Xijia/Card/UserName/{userName}
GET /Xijia/Card/CardMac/{cardMac}/{IsHex?}
```

三个接口经 MediatR Query 调用一卡通系统，直接透传一卡通原始 JSON 文本（非统一 `code/msg/data`）。

### 3.6 CAS 单点登录（`CdutCasController`）

提供 `/connect/oauth2/cdutcas/{serviceUrl}/`、`/connect/cdutcas/redirect/{guid}/`、`/connect/cdutcas/logout`、`/connect/cdutcas/logout/callback` 与 `/connect/cdutcas/{guid}/{ticket}/` 等 CAS 登录/回调/登出端点。

---

## 4. 离校系统适配器（`Graduate.Leave.Adapter`）

独立 WebApi，兼容学校毕业生离校系统的旧 ASMX 协议，并把请求转发到主 Api 的 `POST /Graduation`。

### 4.1 接口

```http
GET /GetLibUsersLX.asmx/GetUserInFoLX?n1=学工号&n2=姓名&n3=密钥&n4=1&useCache=true
```

| 参数 | 说明 |
| --- | --- |
| `n1` | 学工号（`studentNumber`） |
| `n2` | 姓名（`studentName`）；支持三种中文形式：标准 URL 百分号编码（如 `%E8%A2%81%E7%8E%A5`）、`\xNN` 字节转义（如 `\xE6\x9D\xA8\xE9\xB9\x8F` → 「杨鹏」，由 `HexEscapeDecoder` 还原）、以及裸 UTF-8 字节（由前置容错代理自动编码，见 4.4） |
| `n3` | 请求密钥，须等于 `LeaveAdapter:ApiKey` |
| `n4` | `1` → `mode=normal`，`2` → `mode=withoutThesis`；其它值参数异常 |
| `useCache` | 默认 `true`，透传下游 |

> 学工号/姓名长度校验交由上游 `/Graduation`，Adapter 仅校验专属的 `n3` 密钥与 `n4` 模式，其余参数直接透传。

### 4.2 响应（原 ASMX 格式，HTTP 200）

```json
{"result":"连接正常","msg":{"stuName":"杨鹏","stuNumber":"2022050219","agreedLX":"1","reason":"已办自助离校"}}
```

- `result`：`连接正常` / `连接失败，参数异常` / `连接失败，IP非法访问` / `连接失败`
- `agreedLX`：`1` 通过、`0` 不通过；不通过时 `reason` 透传下游失败原因
- 异常分支 `msg` 含 `stuName`/`stuNumber`/`stuClass`/`reason`（`error:请勿输入非法字符` 或 `error:数据异常`）

### 4.3 内部结构（单一职责）

- `Controllers/GetLibUsersLXController`：仅接收参数并委托服务
- `Services/LeaveAdapterService`：纯编排（校验 → 调下游 → 映射响应）
- `Services/AdapterRequestValidator`：密钥与离校模式校验/映射
- `Services/LeaveAdapterResponseFactory`：集中 ASMX 响应文案与下游→ASMX 映射
- `Services/HexEscapeDecoder`：`\xNN` 字节转义还原
- `Services/GraduationDownstream` / `IGraduationDownstream`：下游 HTTP 调用
- `Services/HttpContextClientIpResolver` / `IClientIpResolver`：nginx 反代场景客户端 IP 解析（规范化代理头、端口、IPv6、`::ffff:`）
- `Filters/IpWhitelistAttribute` + `Security/`：来源 IP 白名单（规则支持精确 IP/CIDR/通配符/区间/IPv6）
- `Http/InboundTrafficLoggingMiddleware` / `Http/HttpTrafficLoggingHandler`：入站与出站流量日志（不含请求头）
- `Http/` 下容错前置代理 5 组件：`RawRequestLineSanitizer`、`ListenAddressParser`、`TolerantFrontendOptions`、`TolerantHttpFrontend`、`TolerantHttpFrontendHostedService`（见 4.4）
- `DependencyInjection.cs`：按职责分组的 DI 注册扩展

### 4.4 裸 UTF-8 字节 URL 自动适配

学校老系统可能把中文姓名以裸 UTF-8 字节直接拼进 URL（未做百分号编码）。HTTP 请求行按 RFC 只允许 ASCII，Kestrel 在解析阶段即返回 `400`（请求到不了应用），因此 Adapter 内置**前置容错 TCP 代理**自动兼容，无需改动客户端或 nginx：

- 启动时从 `Urls` 解析对外 HTTP 端点（如 `appsettings.Production.json` 的 `http://0.0.0.0:5003`），分配一个空闲回环端口给 Kestrel；对外端口由前置代理接管，启动日志形如 `容错前置代理已启动：0.0.0.0:5003 -> 127.0.0.1:<随机端口>`
- 代理逐字节读取请求行，仅把 `request-target` 中 `>= 0x80` 的裸字节转成 `%XX`（已编码 `%XX` 与纯 ASCII 幂等不变），再转发给内部 Kestrel；请求头、请求体、响应双向透传
- 仅适用于明文 HTTP/1.x（TLS 由 Nginx 终止）；未配置 `Urls` 或首个地址为 `https://` 时不启用，回退 Kestrel 直连

也可改用 **nginx Lua** 在 `rewrite_by_lua` 阶段完成编码（少一跳本地转发、改动集中在 nginx，需 nginx 编译 `lua_nginx_module`）：用 `ngx.req.get_uri_args` + `ngx.escape_uri` + `ngx.req.set_uri_args` 对含裸高字节的参数值重编码，并加快速路径 `request_uri:find("[\128-\255]")` 使纯 ASCII 请求零开销。两种方案对已编码请求均幂等，可择一使用；并存亦不冲突。

---

## 5. 缓存

缓存统一下沉到 LSP 请求出口 `LibspApiClient`，全应用共享同一份进程内 `IMemoryCache`：

- 过期时间由 `OpenLibspCn:CacheMinutes` 控制（默认 5 分钟，0 禁用）
- 仅缓存只读端点（`basicinfo`、`userLoanDetail`、`extendField` 查询）中 `success=true` 且 `data!=null` 的响应；写操作不缓存
- `useCache=true` 命中直接返回；`useCache=false` 跳过读取并刷新缓存
- 按用户失效：离校注销成功后经 `IReaderCacheInvalidator` 按 `primaryId` 清除该用户相关缓存
- 缓存条目记录实际拉取时刻 `FetchedAt`，用于 `/Reader` 的数据新鲜度展示
- 同一 key 的并发未命中请求合并为一次上游查询；仅单实例内存共享，重启清空

---

## 6. IP 白名单

两个 WebApi 均提供**无参 `[IpWhitelist]` 特性**（可标注在控制器或 Action 上），按控制器名匹配配置文件中的策略：

```json
"IpWhitelist": {
  "TrustedForwardedHeaders": [ "X-Real-IP", "REMOTE-HOST", "X-Forwarded-For" ],
  "Policies": {
    "Reader":      [ "192.168.240.0/20", "202.115.142.0/24", "172.26.0.0/16" ],
    "Graduation":  [ "202.115.142.0/24", "192.168.240.0/20", "172.26.0.0/16" ],
    "XiJia":       [ "192.168.240.0/20", "202.115.142.0/24", "127.0.0.1/8", "202.115.128.2" ]
  }
}
```

- 配置键优先匹配 `{控制器名}/{Action名}`，回退到 `{控制器名}`；主 Api 未配置任何策略时放行，Adapter 未配置时默认拒绝
- 规则支持精确 IP、CIDR、通配符（`192.168.*.*`）、区间（`192.168.1.10-192.168.1.20`）、IPv6 及 `::ffff:` 映射归一化
- 来源 IP 提取适配 Nginx 反代，两个 WebApi 顺序略有不同：
  - 主 Api（`ClientIpExtractor`）：`X-Real-IP` → `REMOTE-HOST` → `X-Forwarded-For`（末项）→ `RemoteIpAddress`；`TrustForwardedHeaders` 默认 `true`
  - Adapter（`HttpContextClientIpResolver`）：`X-Real-IP` → `X-Forwarded-For`（首段）→ `X-Original-For` → `RemoteIpAddress`，并做端口剥离、完整 IPv6 保留、`::ffff:` 还原与白名单规范化
  - 部署于 Nginx 后时应确保 `X-Real-IP` 用 `$remote_addr` 覆盖客户端伪造头
- 拒绝时主 Api 返回 403 统一格式；Adapter 返回原 ASMX 格式「连接失败，IP非法访问」（HTTP 200）

---

## 7. 日志

- 主 Api：出站 HTTP 响应日志（`HttpTrafficLoggingHandler`），打印方法/URI/状态码/响应体
- Adapter：入站流量日志中间件（`InboundTrafficLoggingMiddleware`，记录 `/GetLibUsersLX.asmx` 请求参数与响应体）与出站请求+响应日志（`HttpTrafficLoggingHandler`，打印请求体与响应体），不含请求头，便于排查上游问题
- 日志级别由 `Logging:LogLevel` 控制：默认 `Information`，`Microsoft.AspNetCore` 与 `System.Net.Http.HttpClient` 为 `Warning`（过滤 `IHttpClientFactory` 的 `Start processing` / `Sending HTTP request` / `Received HTTP response` 流水日志）

---

## 8. 错误处理

异常经 `ExceptionHandlingMiddleware` 责任链（Validation / Domain / LibspApiException）转换为统一 JSON；模型绑定失败也按路径输出统一格式而非框架 ProblemDetails。错误响应按路径选择格式：

- `/YunTu`、`/Graduation`、`/Reader` 等：`{"code", "msg", "data:null"}`
- 其他路径：`{"success":false, "errCode", "message", "data:null"}`

---

## 9. 部署注意事项

1. `Scalar` 与 OpenAPI 文档仅 `Development` 环境映射；如需生产开启，调整 `Program.cs`。
2. 生产环境通过环境变量或密钥服务提供凭据，不要提交到仓库。
3. LSP OAuth token 由 `LibspTokenProvider` 内存缓存，上游返回 401 时自动刷新并重试一次；默认 HttpClient 超时 30 秒。
4. 内存缓存仅限单实例；多实例部署各进程缓存不共享。
5. 使用 `Production` 环境时监听地址取自各项目 `appsettings.Production.json`；Adapter 由前置容错代理接管对外 `Urls` 端口、内部 Kestrel 监听回环（见 4.4）。如需 Nginx 反代，请用 `proxy_set_header X-Real-IP $remote_addr;` 覆盖客户端伪造头；主 Api 应限制仅监听本机。
6. Adapter 的 `LeaveAdapter:ApiKey` 必须与学校离校系统 `n3` 一致（生产建议用环境变量 `LeaveAdapter__ApiKey` 注入）；`LeaveAdapter:GraduationBaseUrl` 指向提供 `/Graduation` 的主 Api。
7. `AutoMapper 17.0.0` 与 `MediatR 15.0.0` 为商业许可组件：开发/测试无需 license，生产环境需配置有效 license。
8. `global.json` 配置测试运行器为 Microsoft.Testing.Platform；`dotnet test` 使用 `xunit.v3`。

---

## 10. 相关文件

| 路径 | 说明 |
| --- | --- |
| `Directory.Packages.props` | NuGet 包版本统一管理 |
| `global.json` | 测试运行器配置 |
| `src/LibAuth.Cdut.Edu.Cn.Api/` | 主 WebApi 表现层、启动入口、配置、异常处理、白名单 |
| `src/LibAuth.Cdut.Edu.Cn.Application/` | MediatR 查询/处理器/校验、DTO、映射、安全策略 |
| `src/LibAuth.Cdut.Edu.Cn.Domain/` | 领域值对象、规则、端口接口 |
| `src/LibAuth.Cdut.Edu.Cn.Infrastructure/` | LSP/论文/一卡通/CAS 网关、OAuth、缓存实现 |
| `src/Graduate.Leave.Adapter/` | 学校离校系统适配器（独立 WebApi） |
| `tests/LibAuth.Cdut.Edu.Cn.Tests/` | 领域、应用、基础设施、安全与 Adapter 单元测试 |
