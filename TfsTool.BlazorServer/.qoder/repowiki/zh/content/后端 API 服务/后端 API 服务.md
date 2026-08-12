# 后端 API 服务

<cite>
**本文引用的文件**
- [Program.cs](file://TfsTool.ApiService/Program.cs)
- [TfsTool.ApiService.csproj](file://TfsTool.ApiService/TfsTool.ApiService.csproj)
- [TfsProxyController.cs](file://TfsTool.ApiService/Controllers/TfsProxyController.cs)
- [ChangesetHistoryProxyController.cs](file://TfsTool.ApiService/Controllers/ChangesetHistoryProxyController.cs)
- [ChangesetStatusController.cs](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs)
- [ConfigController.cs](file://TfsTool.ApiService/Controllers/ConfigController.cs)
- [NotificationController.cs](file://TfsTool.ApiService/Controllers/NotificationController.cs)
- [TfsApiProxyService.cs](file://TfsTool.ApiService/Services/TfsApiProxyService.cs)
- [ChangesetStatusService.cs](file://TfsTool.ApiService/Services/ChangesetStatusService.cs)
- [ChangesetStatusEntity.cs](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs)
- [CompareRequest.cs](file://TfsTool.ApiService/Models/CompareRequest.cs)
- [appsettings.json](file://TfsTool.ApiService/appsettings.json)
- [ProjectInfo.cs](file://TfsTool.Core/Models/ProjectInfo.cs)
- [DingdingNotificationService.cs](file://TfsTool.Core/Services/DingdingNotificationService.cs)
</cite>

## 更新摘要
**所做更改**
- 新增了 ConfigController（项目配置管理）控制器，提供项目列表查询功能
- 新增了 NotificationController（钉钉通知集成）控制器，支持钉钉机器人通知发送
- 完善了双前端架构支持，提供统一的 RESTful 接口
- 增强了配置管理功能，支持动态项目配置解析
- 新增了钉钉通知签名验证和安全机制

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
10. [附录：API 使用示例与集成指导](#附录api-使用示例与集成指导)

## 简介
本文件面向 TfsTool.BlazorServer 的后端 API 服务，系统性阐述基于 ASP.NET Core MVC 的 Web API 配置与实现，涵盖中间件管道、CORS 配置、服务分离架构、代理控制器设计、业务服务层（TFS 集成、数据处理与业务逻辑封装）、控制器层（RESTful 设计与错误处理）、数据访问层（EntityFramework 与 SQLite）以及性能与安全建议。同时提供 API 使用示例与集成指导，帮助开发者快速上手。

## 项目结构
后端 API 服务位于 TfsTool.ApiService 工程中，采用"控制器-服务-数据访问-模型"的分层组织方式，配合 ASP.NET Core MVC 与服务分离架构，形成清晰的职责边界与可扩展的微服务模式。

```mermaid
graph TB
subgraph "ASP.NET Core MVC"
P["Program.cs<br/>启动与服务配置"]
S["中间件管道<br/>CORS + 控制器路由"]
end
subgraph "代理控制器层"
C1["TfsProxyController<br/>TFS 操作代理"]
C2["ChangesetHistoryProxyController<br/>变更集历史代理"]
end
subgraph "业务控制器层"
C3["ChangesetStatusController<br/>状态管理"]
C4["ConfigController<br/>配置管理"]
C5["NotificationController<br/>通知代理"]
end
subgraph "服务层"
SVC1["TfsApiProxyService<br/>TFS API 代理"]
SVC2["ChangesetStatusService<br/>状态管理服务"]
end
subgraph "数据访问层"
D1["SQLite 数据库<br/>ChangesetStatus 表"]
end
subgraph "配置与模型"
CFG["appsettings.json<br/>应用配置"]
M1["CompareRequest 等模型"]
M2["ProjectInfo<br/>项目信息模型"]
end
P --> S
S --> C1
S --> C2
S --> C3
S --> C4
S --> C5
C1 --> SVC1
C2 --> SVC1
C3 --> SVC2
C4 --> CFG
C5 --> CFG
SVC1 --> CFG
SVC2 --> D1
SVC1 --> SVC2
```

**图表来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetHistoryProxyController.cs:1-54](file://TfsTool.ApiService/Controllers/ChangesetHistoryProxyController.cs#L1-L54)
- [ChangesetStatusController.cs:1-343](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L343)
- [ConfigController.cs:1-80](file://TfsTool.ApiService/Controllers/ConfigController.cs#L1-L80)
- [NotificationController.cs:1-101](file://TfsTool.ApiService/Controllers/NotificationController.cs#L1-L101)
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [ChangesetStatusService.cs:1-485](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L485)

**章节来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [TfsTool.ApiService.csproj:1-20](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L1-L20)

## 核心组件
- **ASP.NET Core MVC 启动**：基于 WebApplicationBuilder 的现代化启动流程，支持依赖注入和中间件管道。
- **服务分离架构**：TFS 操作通过 TfsProxyController 代理到独立的 TfsService，实现松耦合设计。
- **代理控制器**：TfsProxyController 和 ChangesetHistoryProxyController 负责将请求转发到 TfsService，并在需要时合并本地状态。
- **业务控制器**：ChangesetStatusController 提供完整的变更集状态 CRUD 操作，ConfigController 管理项目配置，NotificationController 处理钉钉通知。
- **服务层**：TfsApiProxyService 处理 HTTP 通信，ChangesetStatusService 管理 SQLite 数据持久化。
- **数据访问层**：使用 Microsoft.Data.Sqlite 替代 System.Data.SQLite，提供更好的 .NET 8 支持。
- **配置管理**：通过 appsettings.json 集中管理数据库路径、TFS 服务地址、项目配置和通知设置。
- **双前端支持**：支持 Blazor Server 和 Angular 双前端架构，提供统一的 RESTful 接口。

**章节来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [TfsProxyController.cs:1-183](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L1-L183)
- [ChangesetHistoryProxyController.cs:1-54](file://TfsTool.ApiService/Controllers/ChangesetHistoryProxyController.cs#L1-L54)
- [ChangesetStatusService.cs:1-485](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L485)

## 架构总览
下图展示从客户端到服务端的典型调用链路，包括代理转发、状态合并和数据持久化。

```mermaid
sequenceDiagram
participant Client as "客户端"
participant API as "ASP.NET Core MVC"
participant Proxy as "代理控制器"
participant Service as "TfsService"
participant Local as "本地状态服务"
participant DB as "SQLite 数据库"
Client->>API : "HTTP 请求"
API->>Proxy : "路由匹配"
Proxy->>Service : "转发 TFS 请求"
Service-->>Proxy : "返回 TFS 数据"
Proxy->>Local : "获取本地状态"
Local->>DB : "查询状态数据"
DB-->>Local : "返回状态记录"
Local-->>Proxy : "合并状态信息"
Proxy-->>Client : "返回完整响应"
```

**图表来源**
- [TfsProxyController.cs:52-81](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L52-L81)
- [TfsApiProxyService.cs:23-45](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L23-L45)
- [ChangesetStatusService.cs:319-348](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L319-L348)

## 详细组件分析

### ASP.NET Core MVC 启动与配置
- **现代化启动**：使用 WebApplicationBuilder 替代传统的 OWIN 配置，提供更好的开发体验。
- **依赖注入**：通过 AddControllers 和 AddHttpClient 配置服务注册。
- **CORS 配置**：允许所有来源的跨域访问，支持前后端分离部署。
- **服务注册**：注册 TfsApiProxyService 和 ChangesetStatusService 为 Scoped 服务。
- **中间件管道**：启用 CORS 和控制器路由映射。

```mermaid
flowchart TD
Start(["应用启动"]) --> Builder["创建 WebApplicationBuilder"]
Builder --> Controllers["注册控制器<br/>Newtonsoft.Json 支持"]
Builder --> Cors["配置 CORS<br/>允许所有来源"]
Builder --> HttpClient["注册 HTTP 客户端<br/>TfsService 基础地址"]
Builder --> Services["注册服务<br/>TfsApiProxyService<br/>ChangesetStatusService"]
Builder --> App["构建 WebApplication"]
App --> Middleware["配置中间件<br/>UseCors + MapControllers"]
App --> Run["启动服务<br/>绑定 0.0.0.0:9000"]
```

**图表来源**
- [Program.cs:3-40](file://TfsTool.ApiService/Program.cs#L3-L40)

**章节来源**
- [Program.cs:1-41](file://TfsTool.ApiService/Program.cs#L1-L41)
- [TfsTool.ApiService.csproj:9-17](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L9-L17)

### 代理控制器层
- **TfsProxyController**
  - compare：POST /api/tfs/compare，直接转发到 TfsService 的 compare 接口。
  - comparewithstatus：POST /api/tfs/comparewithstatus，执行 TFS 比较并合并本地状态。
  - mergecandidates：POST /api/tfs/mergecandidates，获取合并候选项。
  - projects：GET /api/tfs/projects，获取项目列表。
  - health：GET /api/tfs/health，执行本地和远程健康检查。
  - 状态合并：将本地 ChangesetStatus 数据合并到 TFS 比较结果中。
- **ChangesetHistoryProxyController**
  - query：POST /api/changesethistory/query，转发变更集历史查询请求。
  - 简化设计：专注于变更集历史查询的代理功能。

**章节来源**
- [TfsProxyController.cs:34-146](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L34-L146)
- [ChangesetHistoryProxyController.cs:27-40](file://TfsTool.ApiService/Controllers/ChangesetHistoryProxyController.cs#L27-L40)

### 业务控制器层
- **ChangesetStatusController**
  - get：GET /api/changesetstatus/get，获取指定变更集状态。
  - update：POST /api/changesetstatus/update，更新单个变更集状态。
  - batchupdate：POST /api/changesetstatus/batchupdate，批量更新状态。
  - list：GET /api/changesetstatus/list，按状态筛选变更集。
  - alllite：GET /api/changesetstatus/alllite，获取轻量级状态列表。
  - statistics：GET /api/changesetstatus/statistics，获取状态统计。
  - delete：DELETE /api/changesetstatus/delete/{id}，删除状态记录。
- **ConfigController**
  - projects：GET /api/config/projects，从 AvailableProjects 配置解析项目列表。
  - 动态解析：支持格式化的项目配置字符串解析。
  - 错误处理：完善的异常捕获和日志记录。
- **NotificationController**
  - dingtalk：POST /api/notification/dingtalk，发送钉钉通知，支持签名验证。
  - 安全机制：支持密钥验证和时间戳签名。
  - 错误处理：详细的错误日志和状态码返回。

**章节来源**
- [ChangesetStatusController.cs:29-283](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L29-L283)
- [ConfigController.cs:27-77](file://TfsTool.ApiService/Controllers/ConfigController.cs#L27-L77)
- [NotificationController.cs:31-90](file://TfsTool.ApiService/Controllers/NotificationController.cs#L31-L90)

### 服务层
- **TfsApiProxyService**
  - HTTP 客户端工厂：使用 IHttpClientFactory 创建带基础地址的客户端。
  - 请求转发：支持 GET 和 POST 请求转发到 TfsService。
  - 错误处理：记录详细的请求/响应日志，处理非成功状态码。
  - 超时配置：默认 10 分钟超时，避免长时间阻塞。
- **ChangesetStatusService**
  - SQLite 连接：使用 Microsoft.Data.Sqlite 替代旧版本。
  - 配置驱动：支持通过 ChangesetStatusDbPath 配置数据库路径。
  - 数据库初始化：自动创建表和索引，确保数据完整性。
  - 事务支持：批量更新使用事务保证原子性。
  - 索引优化：状态和更新时间索引提升查询性能。

```mermaid
classDiagram
class TfsProxyController {
+CompareChangesets()
+CompareChangesetsWithStatus()
+GetMergeCandidates()
+GetProjects()
+Health()
}
class ChangesetHistoryProxyController {
+QueryChangesets()
}
class ConfigController {
+GetProjects()
}
class NotificationController {
+SendDingTalkNotification()
}
class TfsApiProxyService {
+PostAsync(path, body)
+GetAsync(path)
}
class ChangesetStatusService {
+GetStatus()
+UpdateStatus()
+BatchUpdateStatus()
+GetAllChangesets()
}
class ChangesetStatusEntity {
+int Id
+string ChangesetId
+ChangesetMergeStatus Status
+DateTime CreatedAt
+DateTime UpdatedAt
}
class ProjectInfo {
+string DisplayName
+string Path
}
TfsProxyController --> TfsApiProxyService : "使用"
TfsProxyController --> ChangesetStatusService : "使用"
ChangesetHistoryProxyController --> TfsApiProxyService : "使用"
ConfigController --> ProjectInfo : "返回"
NotificationController --> TfsApiProxyService : "使用"
ChangesetStatusService --> ChangesetStatusEntity : "管理"
```

**图表来源**
- [TfsProxyController.cs:15-29](file://TfsTool.ApiService/Controllers/TfsProxyController.cs#L15-L29)
- [ChangesetHistoryProxyController.cs:13-22](file://TfsTool.ApiService/Controllers/ChangesetHistoryProxyController.cs#L13-L22)
- [ConfigController.cs:13-22](file://TfsTool.ApiService/Controllers/ConfigController.cs#L13-L22)
- [NotificationController.cs:14-26](file://TfsTool.ApiService/Controllers/NotificationController.cs#L14-L26)
- [TfsApiProxyService.cs:9-18](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L9-L18)
- [ChangesetStatusService.cs:10-50](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L10-L50)
- [ChangesetStatusEntity.cs:11-79](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L11-L79)
- [ProjectInfo.cs:3-7](file://TfsTool.Core/Models/ProjectInfo.cs#L3-L7)

**章节来源**
- [TfsApiProxyService.cs:1-73](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L1-L73)
- [ChangesetStatusService.cs:1-485](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L485)

### 数据访问层（Microsoft.Data.Sqlite 与 SQLite）
- **数据库连接**：使用 ChangesetStatusDbPath 配置，支持自定义数据库路径。
- **表结构**：ChangesetStatus 表包含完整的变更集状态信息。
- **索引优化**：状态和更新时间索引提升查询性能。
- **事务支持**：批量操作使用事务确保数据一致性。
- **参数化查询**：避免 SQL 注入攻击。

**章节来源**
- [ChangesetStatusService.cs:75-104](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L75-L104)
- [ChangesetStatusEntity.cs:10-79](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L10-L79)

### 配置管理
- **应用配置**：通过 appsettings.json 管理所有运行时配置。
- **数据库路径**：ChangesetStatusDbPath 支持自定义 SQLite 数据库位置。
- **服务地址**：TfsServiceUrl 指定 TfsService 的基础地址。
- **项目配置**：AvailableProjects 定义可用的项目列表，支持格式化配置。
- **通知配置**：DingTalkWebhookUrl 和 DingTalkSecret 支持钉钉机器人通知。
- **安全配置**：支持钉钉通知的密钥验证和签名机制。

**章节来源**
- [appsettings.json:1-16](file://TfsTool.ApiService/appsettings.json#L1-L16)

## 依赖关系分析
- **框架依赖**
  - Microsoft.NET.Sdk.Web：.NET 8 Web 应用程序 SDK
  - Microsoft.AspNetCore.Mvc.NewtonsoftJson：JSON 序列化支持
  - Microsoft.Data.Sqlite：SQLite 数据库访问
  - Newtonsoft.Json：JSON 处理
- **项目依赖**
  - TfsTool.Core：共享模型和业务接口
- **外部服务**
  - TfsService：独立的 TFS 操作服务
  - 钉钉机器人：第三方通知服务

```mermaid
graph LR
Proj["TfsTool.ApiService.csproj"] --> NET["Microsoft.NET.Sdk.Web"]
Proj --> MVC["Microsoft.AspNetCore.Mvc.NewtonsoftJson"]
Proj --> SQLITE["Microsoft.Data.Sqlite"]
Proj --> JSON["Newtonsoft.Json"]
Proj --> CORE["TfsTool.Core"]
API["ASP.NET Core MVC"] --> PROXY["TfsProxyController"]
API --> HISTORY["ChangesetHistoryProxyController"]
API --> STATUS["ChangesetStatusController"]
API --> CONFIG["ConfigController"]
API --> NOTIFICATION["NotificationController"]
PROXY --> SERVICE["TfsService"]
STATUS --> DB["SQLite 数据库"]
CONFIG --> CORE["ProjectInfo 模型"]
NOTIFICATION --> CORE["DingdingNotificationService"]
STATUS --> DB
```

**图表来源**
- [TfsTool.ApiService.csproj:9-17](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L9-L17)

**章节来源**
- [TfsTool.ApiService.csproj:1-20](file://TfsTool.ApiService/TfsTool.ApiService.csproj#L1-L20)

## 性能考虑
- **连接池管理**：Microsoft.Data.Sqlite 提供更好的连接池支持，建议合理配置连接字符串。
- **索引优化**：确保状态和更新时间索引有效利用，避免全表扫描。
- **代理缓存**：对于频繁查询的 TFS 数据，可以考虑在代理层添加缓存机制。
- **批量操作**：ChangesetStatusService 的批量更新使用事务，提升性能和数据一致性。
- **超时配置**：TfsService 默认 10 分钟超时，可根据实际需求调整。
- **并发控制**：NotificationController 支持异步处理，提高并发性能。

## 故障排查指南
- **服务启动失败**
  - 检查端口 9000 是否被占用
  - 验证 appsettings.json 配置是否正确
  - 确认 TfsServiceUrl 指向正确的 TfsService 地址
- **代理请求失败**
  - 检查 TfsService 是否正常运行
  - 查看 TfsApiProxyService 的日志输出
  - 验证网络连通性和防火墙设置
- **数据库连接问题**
  - 确认 ChangesetStatusDbPath 指向的路径可写
  - 检查 SQLite 文件权限
  - 验证数据库文件完整性
- **状态合并异常**
  - 检查 ChangesetStatusService 的数据库初始化
  - 验证 ChangesetId 格式和项目路径匹配
- **配置解析失败**
  - 检查 AvailableProjects 格式是否正确
  - 验证项目配置字符串的分隔符
- **钉钉通知失败**
  - 验证 DingTalkWebhookUrl 配置
  - 检查密钥验证和时间戳签名
  - 查看详细的错误日志

**章节来源**
- [Program.cs:39-40](file://TfsTool.ApiService/Program.cs#L39-L40)
- [TfsApiProxyService.cs:37-42](file://TfsTool.ApiService/Services/TfsApiProxyService.cs#L37-L42)
- [ChangesetStatusService.cs:75-104](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L75-L104)

## 结论
该后端 API 服务已成功从 OWIN 自托管迁移到 ASP.NET Core MVC，采用了现代化的服务分离架构。通过引入 TfsProxyController 和 ChangesetHistoryProxyController 代理控制器，实现了与独立 TfsService 的松耦合集成。新增的 ConfigController 和 NotificationController 进一步增强了系统的配置管理和通知能力。新的架构提供了更好的可维护性、扩展性和性能表现，适合在企业环境中部署和使用。

## 附录：API 使用示例与集成指导

### 代理控制器 API
- **变更集比较（含本地状态）**
  - POST /api/tfs/comparewithstatus
  - 请求体：包含 TfsUrl、SourceProjectPath、TargetProjectPath、StartDate、EndDate
  - 返回：合并后的变更集列表，包含本地状态信息

- **获取合并候选项**
  - POST /api/tfs/mergecandidates
  - 请求体：包含 TfsUrl、SourcePath、TargetPath
  - 返回：候选变更集信息列表

- **获取项目列表**
  - GET /api/tfs/projects?config={配置字符串}&tfsUrl={TFS 地址}
  - 返回：解析后的项目列表

- **健康检查**
  - GET /api/tfs/health
  - 返回：本地和远程服务健康状态

### 业务控制器 API
- **变更集状态管理**
  - GET /api/changesetstatus/get?changesetId={}&sourceProjectPath={}&targetProjectPath={}
  - POST /api/changesetstatus/update
  - POST /api/changesetstatus/batchupdate
  - GET /api/changesetstatus/list?sourceProjectPath={}&targetProjectPath={}&status={}
  - GET /api/changesetstatus/alllite?sourceProjectPath={}&targetProjectPath={}
  - GET /api/changesetstatus/statistics?sourceProjectPath={}&targetProjectPath={}
  - DELETE /api/changesetstatus/delete/{id}

- **配置管理**
  - GET /api/config/projects
  - 返回：解析后的项目配置列表

- **钉钉通知**
  - POST /api/notification/dingtalk
  - 请求体：包含通知内容
  - 返回：发送结果和状态

### 配置管理 API
- **项目配置解析**
  - GET /api/config/projects
  - 格式：DisplayName|Path;DisplayName|Path;...
  - 返回：ProjectInfo 对象列表

### 钉钉通知 API
- **通知发送**
  - POST /api/notification/dingtalk
  - 请求体：{ "content": "通知内容" }
  - 支持签名验证：自动计算时间戳和签名
  - 返回：{ "success": true, "message": "通知发送成功" }

### 集成建议
- **服务部署**
  - 建议将 ApiService 和 TfsService 分别部署在不同容器中
  - 使用 Docker Compose 管理多服务部署
- **配置管理**
  - 在生产环境使用环境变量覆盖 appsettings.json
  - 配置数据库路径到持久化存储卷
  - 设置钉钉机器人的 Webhook 和密钥
- **监控与日志**
  - 配置 Application Insights 或类似监控工具
  - 设置适当的日志级别和轮转策略
- **安全考虑**
  - 在生产环境限制 CORS 来源
  - 使用 HTTPS 和身份验证
  - 定期更新依赖包和修复安全漏洞
- **双前端支持**
  - Blazor Server 和 Angular 前端均可通过统一 API 接口访问
  - 确保前后端版本兼容性
  - 配置适当的缓存策略