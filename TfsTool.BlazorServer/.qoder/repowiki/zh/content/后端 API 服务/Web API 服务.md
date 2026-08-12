# Web API 服务

<cite>
**本文引用的文件**
- [Program.cs](file://TfsTool.ApiService/Program.cs)
- [TfsTool.ApiService.csproj](file://TfsTool.ApiService/TfsTool.ApiService.csproj)
- [ConfigController.cs](file://TfsTool.ApiService/Controllers/ConfigController.cs)
- [NotificationController.cs](file://TfsTool.ApiService/Controllers/NotificationController.cs)
- [TfsProxyController.cs](file://TfsTool.ApiService/Controllers/TfsProxyController.cs)
- [ChangesetStatusController.cs](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs)
- [TfsApiProxyService.cs](file://TfsTool.ApiService/Services/TfsApiProxyService.cs)
- [ChangesetStatusService.cs](file://TfsTool.ApiService/Services/ChangesetStatusService.cs)
- [ChangesetStatusEntity.cs](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs)
- [appsettings.json](file://TfsTool.ApiService/appsettings.json)
- [Program.cs](file://TfsTool.TfsService/Program.cs)
- [TfsController.cs](file://TfsTool.TfsService/Controllers/TfsController.cs)
- [TfsTool.TfsService.csproj](file://TfsTool.TfsService/TfsTool.TfsService.csproj)
- [DingdingNotificationService.cs](file://TfsTool.Core/Services/DingdingNotificationService.cs)
- [INotificationService.cs](file://TfsTool.Core/Services/INotificationService.cs)
</cite>

## 更新摘要
**所做更改**
- 新增了 ConfigController 和 NotificationController 两个新的业务控制器
- 增强了项目配置管理和钉钉通知功能
- 更新了 API 接口参考，新增配置查询和钉钉通知接口
- 扩展了服务分离架构，增加了通知服务抽象
- 更新了启动配置和依赖注入注册
- 新增了钉钉 Webhook 配置和安全签名机制

## 目录
1. [简介](#简介)
2. [项目结构](#项目结构)
3. [核心组件](#核心组件)
4. [架构总览](#架构总览)
5. [详细组件分析](#详细组件分析)
6. [依赖关系分析](#依赖关系分析)
7. [性能考虑](#性能考虑)
8. [故障排查指南](#故障排查指南)
9. [结论](#结论)
10. [附录](#附录)

## 简介
本文档面向 TfsTool.BlazorServer 的 Web API 服务，系统性阐述其现代化的 ASP.NET Core 架构实现、服务分离设计、中间件管道设计、路由与 RESTful API 设计、启动配置与端口管理、以及性能监控、错误处理与安全配置的最佳实践。该服务采用 ASP.NET Core 自托管在 .NET 8 环境中，通过服务分离架构实现 ApiService（代理层）和 TfsService（内部服务层）的职责划分，提供基于属性路由的 REST API。

**更新** 新增了 ConfigController 和 NotificationController，增强了项目配置管理和钉钉通知功能，完善了 API 服务的业务能力

## 项目结构
- ApiService：现代化的 ASP.NET Core API 服务，作为代理层，包含控制器、服务、数据访问与日志。
- TfsService：内部 TFS 操作服务，提供底层 TFS 功能。
- Web：Blazor Server 前端应用，负责调用 ApiService 并展示结果。
- Core：共享模型与接口定义，如变更集合并状态枚举、通知服务接口等。

```mermaid
graph TB
subgraph "ApiService"
P["Program.cs<br/>ASP.NET Core 启动与配置"]
CC["ConfigController.cs<br/>配置管理控制器"]
NC["NotificationController.cs<br/>通知控制器"]
TPC["TfsProxyController.cs<br/>TFS 代理控制器"]
CSC["ChangesetStatusController.cs<br/>状态管理控制器"]
SV1["TfsApiProxyService.cs"]
SV2["ChangesetStatusService.cs"]
MD1["ChangesetStatusEntity.cs"]
end
subgraph "TfsService"
TS_P["Program.cs<br/>OWIN 自托管服务"]
TS_C["TfsController.cs<br/>内部 TFS 控制器"]
end
subgraph "Web"
CFG["appsettings.json<br/>前端配置"]
end
subgraph "Core"
ST["ChangesetMergeStatus.cs"]
NS["INotificationService.cs<br/>通知服务接口"]
DNS["DingdingNotificationService.cs<br/>钉钉通知实现"]
end
P --> CC
P --> NC
P --> TPC
P --> CSC
CC --> NS
NC --> DNS
TPC --> SV1
CSC --> SV2
SV2 --> MD1
CFG --> |"ApiServiceUrl"| P
TS_P --> TS_C
ST --> CSC
```

**图表来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [ConfigController.cs:1-80](file://TfsTool.ApiService/Controllers/ConfigController.cs#L1-L80)
- [NotificationController.cs:1-101](file://TfsTool.ApiService/Controllers/NotificationController.cs#L1-L101)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetStatusController.cs:1-343](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L343)
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [ChangesetStatusService.cs:1-200](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L200)
- [ChangesetStatusEntity.cs:1-81](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L1-L81)
- [Program.cs:1-192](file://TfsTool.TfsService/Program.cs#L1-L192)
- [TfsController.cs:1-89](file://TfsTool.TfsService/Controllers/TfsController.cs#L1-L89)
- [INotificationService.cs:1-6](file://TfsTool.Core/Services/INotificationService.cs#L1-L6)
- [DingdingNotificationService.cs:1-27](file://TfsTool.Core/Services/DingdingNotificationService.cs#L1-L27)

**章节来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [TfsTool.ApiService.csproj:1-20](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L1-L20)

## 核心组件
- **ASP.NET Core 启动与配置**：使用 WebApplicationBuilder 创建应用，支持依赖注入和中间件管道。
- **服务分离架构**：ApiService 作为代理层，TfsService 作为内部服务层，通过 HTTP 通信实现解耦。
- **现代化中间件**：启用 CORS（允许所有来源）、HTTP 请求日志记录、依赖注入容器。
- **控制器层**：提供配置管理、通知管理、TFS 操作代理、变更集状态管理等 REST 接口。
- **服务层**：封装 HTTP 客户端调用和 SQLite 数据持久化，提供事务化批量更新。
- **通知服务**：基于 INotificationService 接口的抽象设计，支持多种通知渠道。
- **日志系统**：基于 ASP.NET Core 内置日志记录，支持结构化日志。

**更新** 新增了 ConfigController 和 NotificationController，扩展了 API 服务能力

**章节来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [ConfigController.cs:1-80](file://TfsTool.ApiService/Controllers/ConfigController.cs#L1-L80)
- [NotificationController.cs:1-101](file://TfsTool.ApiService/Controllers/NotificationController.cs#L1-L101)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetStatusController.cs:1-343](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L343)
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [ChangesetStatusService.cs:1-200](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L200)

## 架构总览
下图展示了现代化的双服务架构，从客户端请求到响应的端到端流程，包括 ApiService 代理层、TfsService 内部服务层与数据存储。

```mermaid
sequenceDiagram
participant Client as "客户端"
participant API as "ApiService"
participant Config as "ConfigController"
participant Notify as "NotificationController"
participant Proxy as "TfsApiProxyService"
participant TFS as "TfsService"
participant Store as "SQLite/EF"
Client->>API : "HTTP 请求"
API->>API : "ASP.NET Core 中间件"
API->>Config : "配置查询"
Config->>API : "配置数据"
API->>Notify : "通知发送"
Notify->>Notify : "钉钉签名验证"
Notify->>API : "通知结果"
API->>Proxy : "HTTP 转发"
Proxy->>TFS : "HTTP 请求"
TFS->>TFS : "OWIN Web API"
TFS->>Store : "TFS 操作"
Store-->>TFS : "返回结果"
TFS-->>Proxy : "返回响应"
Proxy-->>API : "返回响应"
API-->>Client : "HTTP 响应"
```

**图表来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [ConfigController.cs:28-47](file://TfsTool.ApiService/Controllers/ConfigController.cs#L28-L47)
- [NotificationController.cs:32-90](file://TfsTool.ApiService/Controllers/NotificationController.cs#L32-L90)
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [Program.cs:1-192](file://TfsTool.TfsService/Program.cs#L1-L192)

## 详细组件分析

### ASP.NET Core 自托管与服务分离
- **现代化启动**：使用 WebApplicationBuilder 替代传统 OWIN 配置，支持依赖注入和中间件管道。
- **服务分离**：ApiService 专注于代理和状态管理，TfsService 专注于底层 TFS 操作，通过 HTTP 通信实现解耦。
- **端口绑定**：使用通配符地址绑定所有网络接口，支持局域网访问。
- **跨平台兼容**：基于 .NET 8，支持 Windows、Linux 和 macOS 平台。

**更新** 移除了 OWIN URL 预留机制，采用 ASP.NET Core 内置的端口绑定和跨平台支持

```mermaid
flowchart TD
Start(["ASP.NET Core 启动"]) --> Build["WebApplicationBuilder 构建"]
Build --> Config["配置依赖注入"]
Config --> Middleware["配置中间件管道"]
Middleware --> Run["启动服务监听端口"]
Run --> End(["服务运行"])
```

**图表来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)

**章节来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)

### 中间件管道设计
- **CORS 配置**：启用 AllowAnyOrigin、AllowAnyMethod、AllowAnyHeader，支持跨域访问。
- **依赖注入**：自动解析控制器依赖，支持服务生命周期管理。
- **HTTP 请求处理**：基于 ASP.NET Core 内置的 HTTP 请求处理机制。

**更新** 移除了自定义 OWIN 中间件，采用 ASP.NET Core 内置中间件

```mermaid
flowchart TD
In(["请求进入"]) --> CORS["CORS 配置"]
CORS --> DI["依赖注入解析"]
DI --> Controller["控制器调用"]
Controller --> Out(["响应返回"])
```

**图表来源**
- [Program.cs:9-18](file://TfsTool.ApiService/Program.cs#L9-L18)

**章节来源**
- [Program.cs:9-18](file://TfsTool.ApiService/Program.cs#L9-L18)

### 路由与 RESTful API 设计
- **属性路由**：控制器使用 [ApiController] 和 [Route] 特性明确暴露 REST 端点。
- **配置管理**：GET /api/config/projects 获取项目配置列表。
- **通知管理**：POST /api/notification/dingtalk 发送钉钉通知，支持签名验证。
- **TFS 代理**：POST /api/tfs/compare 对比变更集、POST /api/tfs/comparewithstatus 合并状态对比、GET /api/tfs/health 健康检查。
- **状态管理**：GET/POST/DELETE /api/changesetstatus/* 变更集状态的完整 CRUD 操作。

**更新** 移除了传统的约定路由，采用纯属性路由设计

```mermaid
classDiagram
class ConfigController {
+GetProjects()
}
class NotificationController {
+SendDingTalkNotification()
}
class TfsProxyController {
+CompareChangesets()
+CompareChangesetsWithStatus()
+GetMergeCandidates()
+GetProjects()
+Health()
}
class ChangesetStatusController {
+GetStatus()
+UpdateStatus()
+BatchUpdateStatus()
+GetChangesetsByStatus()
+GetAllChangesetsLite()
+GetStatistics()
+DeleteStatus()
}
class TfsApiProxyService
class ChangesetStatusService
ConfigController --> TfsApiProxyService : "使用"
ConfigController --> ChangesetStatusService : "使用"
NotificationController --> TfsApiProxyService : "使用"
NotificationController --> ChangesetStatusService : "使用"
TfsProxyController --> TfsApiProxyService : "使用"
TfsProxyController --> ChangesetStatusService : "使用"
```

**图表来源**
- [ConfigController.cs:1-80](file://TfsTool.ApiService/Controllers/ConfigController.cs#L1-L80)
- [NotificationController.cs:1-101](file://TfsTool.ApiService/Controllers/NotificationController.cs#L1-L101)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetStatusController.cs:1-343](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L343)
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [ChangesetStatusService.cs:1-200](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L200)

**章节来源**
- [ConfigController.cs:1-80](file://TfsTool.ApiService/Controllers/ConfigController.cs#L1-L80)
- [NotificationController.cs:1-101](file://TfsTool.ApiService/Controllers/NotificationController.cs#L1-L101)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetStatusController.cs:1-343](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L343)

### 配置管理控制器
- **项目配置查询**：ConfigController 提供 /api/config/projects 端点，从 AvailableProjects 配置中解析项目列表。
- **配置格式**：支持 DisplayName|Path;DisplayName|Path;... 格式的配置字符串。
- **错误处理**：包含完整的异常捕获和日志记录机制。
- **响应格式**：统一的成功/失败响应结构，包含数据和消息。

**新增** ConfigController 提供了项目配置管理功能

**章节来源**
- [ConfigController.cs:1-80](file://TfsTool.ApiService/Controllers/ConfigController.cs#L1-L80)

### 钉钉通知控制器
- **通知发送**：NotificationController 提供 /api/notification/dingtalk 端点，支持发送钉钉文本通知。
- **签名验证**：支持基于密钥的 HMAC-SHA256 签名验证，确保请求安全性。
- **Webhook 集成**：直接转发消息到钉钉机器人 Webhook。
- **错误处理**：包含完整的异常捕获、日志记录和状态码处理。

**新增** NotificationController 提供了钉钉通知功能

**章节来源**
- [NotificationController.cs:1-101](file://TfsTool.ApiService/Controllers/NotificationController.cs#L1-L101)

### 数据模型与状态枚举
- **变更集状态实体**：ChangesetStatusEntity 定义完整的状态数据模型，支持 SQLite 存储。
- **状态枚举**：Pending、NeedMerge、NoNeedMerge、LaterMerge、ManuallyMerged 等状态类型。
- **请求模型**：CompareRequest、MergeCandidatesRequest 等 API 请求数据模型。

**更新** 移除了 EF DbContext，采用 Microsoft.Data.Sqlite 直接访问 SQLite

```mermaid
erDiagram
CHANGESSETSTATUS {
int Id PK
string ChangesetId
string SourceProjectPath
string TargetProjectPath
int Status
string Submitter
string Description
datetime CreatedAt
datetime UpdatedAt
string Operator
string Remark
}
```

**图表来源**
- [ChangesetStatusEntity.cs:1-81](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L1-L81)

**章节来源**
- [ChangesetStatusEntity.cs:1-81](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L1-L81)
- [ChangesetStatusService.cs:75-104](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L75-L104)

### 服务层与数据访问
- **TfsApiProxyService**：基于 IHttpClientFactory 的 HTTP 客户端代理，负责转发请求到 TfsService。
- **ChangesetStatusService**：基于 Microsoft.Data.Sqlite 的数据访问层，提供 CRUD、批量更新和统计功能。
- **TfsService**：内部 TFS 操作服务，提供变更集对比、合并候选查询等底层功能。

**更新** 移除了 EF 和复杂的数据上下文设计，采用简化的关系型数据库访问

```mermaid
sequenceDiagram
participant Ctrl as "控制器"
participant Proxy as "TfsApiProxyService"
participant TFS as "TfsService"
participant DB as "SQLite"
Ctrl->>Proxy : "HTTP 请求"
Proxy->>TFS : "HTTP 转发"
TFS->>DB : "TFS 操作"
DB-->>TFS : "结果"
TFS-->>Proxy : "响应"
Proxy-->>Ctrl : "响应"
```

**图表来源**
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [Program.cs:1-192](file://TfsTool.TfsService/Program.cs#L1-L192)
- [ChangesetStatusService.cs:107-152](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L107-L152)

**章节来源**
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [ChangesetStatusService.cs:1-200](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L200)
- [Program.cs:1-192](file://TfsTool.TfsService/Program.cs#L1-L192)

### 通知服务架构
- **接口抽象**：INotificationService 定义了统一的通知发送接口。
- **钉钉实现**：DingdingNotificationService 提供基于 Webhook 的钉钉通知实现。
- **配置驱动**：通过配置文件管理 Webhook URL 和密钥。
- **异步处理**：支持异步通知发送，提高系统响应性。

**新增** 通知服务架构提供了可扩展的通知机制

**章节来源**
- [INotificationService.cs:1-6](file://TfsTool.Core/Services/INotificationService.cs#L1-L6)
- [DingdingNotificationService.cs:1-27](file://TfsTool.Core/Services/DingdingNotificationService.cs#L1-L27)

## 依赖关系分析
- **包依赖**：Microsoft.AspNetCore.Mvc.NewtonsoftJson、Microsoft.Data.Sqlite、Newtonsoft.Json 等。
- **运行时目标**：.NET 8.0（显著升级，替代了原来的 .NET Framework 4.7.2）。
- **服务通信**：ApiService 通过 HTTP 客户端调用 TfsService，实现服务间的松耦合。
- **通知服务**：通过 INotificationService 接口实现通知服务的抽象和可替换性。

**更新** 移除了 OWIN 和传统 Web API 包依赖，采用现代化的 ASP.NET Core 包

```mermaid
graph LR
Proj["TfsTool.ApiService.csproj"] --> Pkg1["Microsoft.AspNetCore.Mvc.NewtonsoftJson"]
Proj --> Pkg2["Microsoft.Data.Sqlite"]
Proj --> Pkg3["Newtonsoft.Json"]
Core["TfsTool.Core.csproj"] --> NS["INotificationService"]
Core --> DNS["DingdingNotificationService"]
```

**图表来源**
- [TfsTool.ApiService.csproj:9-13](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L9-L13)
- [INotificationService.cs:1-6](file://TfsTool.Core/Services/INotificationService.cs#L1-L6)
- [DingdingNotificationService.cs:1-27](file://TfsTool.Core/Services/DingdingNotificationService.cs#L1-L27)

**章节来源**
- [TfsTool.ApiService.csproj:1-20](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L1-L20)
- [appsettings.json:1-16](file://TfsTool.ApiService/appsettings.json#L1-L16)

## 性能考虑
- **数据库优化**：SQLite 表为 Status 与 UpdatedAt 建立索引，提升查询与统计性能。
- **批量更新事务**：ChangesetStatusService 在批量更新中使用事务，减少多次提交开销。
- **HTTP 客户端复用**：使用 IHttpClientFactory 实现 HTTP 客户端的生命周期管理和连接池复用。
- **依赖注入**：通过依赖注入容器管理服务生命周期，提升性能和可维护性。
- **通知缓存**：钉钉通知服务可以考虑添加请求缓存，避免重复发送相同内容。

**更新** 移除了同步文件日志，采用 ASP.NET Core 内置日志系统

**章节来源**
- [ChangesetStatusService.cs:75-104](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L75-L104)
- [TfsApiProxyService.cs:14-18](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L14-L18)

## 故障排查指南
- **服务启动失败**：检查端口占用情况，确认 .NET 8 运行时已安装。
- **跨域访问问题**：确认 CORS 配置正确，检查浏览器开发者工具中的 CORS 错误。
- **TFS 服务连接失败**：检查 TfsServiceUrl 配置，确认 TfsService 正常运行。
- **数据库连接问题**：确认数据库文件路径可写，检查 SQLite 文件权限。
- **钉钉通知失败**：检查 DingTalkWebhookUrl 和 DingTalkSecret 配置，确认网络连通性。
- **健康检查**：访问 /api/tfs/health 返回健康状态，用于快速判断服务可用性。

**更新** 移除了 OWIN URL 预留相关的故障排查内容

**章节来源**
- [Program.cs:39-40](file://TfsTool.ApiService/Program.cs#L39-L40)
- [TfsProxyController.cs:122-146](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L122-L146)
- [NotificationController.cs:36-42](file://TfsTool.ApiService/Controllers/NotificationController.cs#L36-L42)

## 结论
该 Web API 服务通过现代化的 ASP.NET Core 架构实现了服务分离的设计理念，ApiService 作为代理层提供 RESTful 接口，TfsService 作为内部服务层处理底层 TFS 操作。新增的 ConfigController 和 NotificationController 扩展了 API 服务的功能范围，ConfigController 提供项目配置管理，NotificationController 提供钉钉通知功能。移除了 OWIN 自托管和传统 Web API 控制器基类，采用依赖注入和中间件管道提升了架构的现代化程度。建议在生产环境中增强异常处理、引入结构化日志和连接池优化，并为不同平台提供相应的部署配置。

## 附录

### 启动配置与端口管理
- **端口配置**：默认 9000，可通过 Port 配置项调整。
- **服务分离**：ApiService 和 TfsService 分别监听不同端口（9000 和 9001）。
- **跨平台支持**：基于 .NET 8，支持 Windows、Linux 和 macOS 平台部署。

**更新** 移除了 OWIN URL 预留配置，采用 ASP.NET Core 内置的端口绑定

**章节来源**
- [Program.cs:39-40](file://TfsTool.ApiService/Program.cs#L39-L40)
- [appsettings.json:9-10](file://TfsTool.ApiService/appsettings.json#L9-L10)

### 服务注册与依赖注入
- **依赖注入容器**：使用 ASP.NET Core 内置的依赖注入容器，支持服务生命周期管理。
- **服务注册**：通过 AddControllers、AddHttpClient、AddScoped 等方法注册服务。
- **HTTP 客户端配置**：配置 TfsService 基础地址和超时时间。

**更新** 移除了手动实例化服务的方式，采用依赖注入容器管理

**章节来源**
- [Program.cs:5-30](file://TfsTool.ApiService/Program.cs#L5-L30)

### 安全配置最佳实践
- **CORS 配置**：生产环境建议限制来源而非 AllowAll，配置具体的允许域名。
- **身份认证**：建议增加基于令牌的认证（如 JWT）与授权策略。
- **输入校验**：对所有输入参数进行严格校验与参数化查询，防止注入风险。
- **日志安全**：避免记录敏感字段，仅记录必要的审计信息。
- **通知安全**：钉钉通知支持密钥签名验证，防止未授权访问。

**更新** 移除了 OWIN 中间件的日志记录配置，采用 ASP.NET Core 内置日志系统

**章节来源**
- [Program.cs:9-18](file://TfsTool.ApiService/Program.cs#L9-L18)
- [TfsProxyController.cs:42-46](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L42-L46)
- [NotificationController.cs:52-61](file://TfsTool.ApiService/Controllers/NotificationController.cs#L52-L61)

### API 接口参考
- **配置管理接口**
  - GET /api/config/projects - 获取项目配置列表
- **通知管理接口**
  - POST /api/notification/dingtalk - 发送钉钉通知
- **TFS 代理接口**
  - POST /api/tfs/compare - 对比变更集
  - POST /api/tfs/comparewithstatus - 合并状态对比
  - GET /api/tfs/health - 健康检查
- **状态管理接口**
  - GET/POST/DELETE /api/changesetstatus/* - 变更集状态的完整 CRUD 操作

**新增** ConfigController 和 NotificationController 的 API 接口

**章节来源**
- [ConfigController.cs:27-47](file://TfsTool.ApiService/Controllers/ConfigController.cs#L27-L47)
- [NotificationController.cs:31-90](file://TfsTool.ApiService/Controllers/NotificationController.cs#L31-L90)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetStatusController.cs:1-343](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L343)