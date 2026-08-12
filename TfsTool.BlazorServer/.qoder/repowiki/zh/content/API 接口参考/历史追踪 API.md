# 历史追踪 API

<cite>
**本文引用的文件**
- [ChangesetHistoryController.cs](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs)
- [ChangesetHistoryService.cs](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs)
- [ChangesetInfo.cs](file://TfsTool.Core/Models/ChangesetInfo.cs)
- [ChangesetStatusDbContext.cs](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs)
- [ChangesetStatusEntity.cs](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs)
- [ChangesetStatus.cs](file://TfsTool.ApiService/Models/ChangesetStatus.cs)
- [ChangesetStatusService.cs](file://TfsTool.ApiService/Services/ChangesetStatusService.cs)
- [IChangesetStatusService.cs](file://TfsTool.Core/Services/IChangesetStatusService.cs)
- [ChangesetHistory.razor](file://TfsTool.Web/Pages/ChangesetHistory.razor)
- [TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [appsettings.json](file://TfsTool.Web/appsettings.json)
</cite>

## 目录
1. [简介](#简介)
2. [项目结构](#项目结构)
3. [核心组件](#核心组件)
4. [架构总览](#架构总览)
5. [详细组件分析](#详细组件分析)
6. [依赖关系分析](#依赖关系分析)
7. [性能考量](#性能考量)
8. [故障排查指南](#故障排查指南)
9. [结论](#结论)
10. [附录](#附录)

## 简介
本文件面向“历史追踪 API”，系统性记录变更集历史记录相关的 API 端点、历史数据的存储格式与查询接口，说明历史记录的数据结构与查询参数，并给出时间范围查询、变更集过滤与排序选项的使用方式。同时，文档涵盖本地状态存储（变更集合并状态）的数据模型、索引设计与查询能力，以及审计跟踪与变更记录查询的实际使用示例。

## 项目结构
围绕历史追踪 API 的关键文件分布于三层：
- Web 前端：Blazor 页面负责用户交互与调用 API 客户端
- Web 服务层：ASP.NET Web API 控制器与服务实现具体逻辑
- 核心模型与状态存储：跨层共享的数据模型与本地 SQLite 状态存储

```mermaid
graph TB
subgraph "Web 前端"
WebUI["Blazor 页面<br/>ChangesetHistory.razor"]
ApiClient["API 客户端<br/>TfsApiClient.cs"]
end
subgraph "API 服务"
Ctrl["控制器<br/>ChangesetHistoryController.cs"]
Svc["服务<br/>ChangesetHistoryService.cs"]
Model["核心模型<br/>ChangesetInfo.cs"]
end
subgraph "状态存储"
DbCtx["EF 上下文<br/>ChangesetStatusDbContext.cs"]
DbEntity["实体模型<br/>ChangesetStatusEntity.cs"]
DbSvc["状态服务<br/>ChangesetStatusService.cs"]
Enum["状态枚举<br/>ChangesetStatus.cs"]
end
WebUI --> ApiClient
ApiClient --> Ctrl
Ctrl --> Svc
Svc --> Model
DbSvc --> DbCtx
DbCtx --> DbEntity
DbSvc --> Enum
```

图表来源
- [ChangesetHistoryController.cs:1-48](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L1-L48)
- [ChangesetHistoryService.cs:1-67](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L1-L67)
- [ChangesetInfo.cs:1-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L1-L16)
- [ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)
- [ChangesetStatusEntity.cs:1-81](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L1-L81)
- [ChangesetStatusService.cs:1-546](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L546)
- [ChangesetStatus.cs:1-34](file://TfsTool.ApiService/Models/ChangesetStatus.cs#L1-L34)
- [ChangesetHistory.razor:1-217](file://TfsTool.Web/Pages/ChangesetHistory.razor#L1-L217)
- [TfsApiClient.cs:1-123](file://TfsTool.Web/Services/TfsApiClient.cs#L1-L123)

章节来源
- [ChangesetHistoryController.cs:1-48](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L1-L48)
- [ChangesetHistoryService.cs:1-67](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L1-L67)
- [ChangesetInfo.cs:1-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L1-L16)
- [ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)
- [ChangesetStatusEntity.cs:1-81](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L1-L81)
- [ChangesetStatusService.cs:1-546](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L1-L546)
- [ChangesetStatus.cs:1-34](file://TfsTool.ApiService/Models/ChangesetStatus.cs#L1-L34)
- [ChangesetHistory.razor:1-217](file://TfsTool.Web/Pages/ChangesetHistory.razor#L1-L217)
- [TfsApiClient.cs:1-123](file://TfsTool.Web/Services/TfsApiClient.cs#L1-L123)
- [appsettings.json:1-15](file://TfsTool.Web/appsettings.json#L1-L15)

## 核心组件
- 历史记录查询 API
  - 端点：POST api/changesethistory/query
  - 请求体：ChangesetHistoryRequest（包含 TfsUrl、SourcePath、StartDate、EndDate）
  - 返回：List<ChangesetInfo>，按日期降序排列
- 历史记录服务
  - 通过 TFS 版本控制服务器查询历史，支持时间范围过滤
- 前端集成
  - Blazor 页面提供日期选择与筛选，调用 Web 服务层的 API 客户端
- 状态存储（变更集合并状态）
  - 本地 SQLite 存储，支持状态更新、批量更新、统计查询等
  - EF Core 版本提供数据库初始化与索引定义

章节来源
- [ChangesetHistoryController.cs:19-37](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L19-L37)
- [ChangesetHistoryService.cs:12-42](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L12-L42)
- [ChangesetInfo.cs:3-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L3-L16)
- [ChangesetStatusService.cs:47-85](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L47-L85)
- [ChangesetStatusDbContext.cs:19-86](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L19-L86)
- [ChangesetHistory.razor:158-215](file://TfsTool.Web/Pages/ChangesetHistory.razor#L158-L215)
- [TfsApiClient.cs:68-81](file://TfsTool.Web/Services/TfsApiClient.cs#L68-L81)

## 架构总览
历史追踪 API 的调用链路如下：

```mermaid
sequenceDiagram
participant UI as "Blazor 页面<br/>ChangesetHistory.razor"
participant Client as "API 客户端<br/>TfsApiClient.cs"
participant Ctrl as "控制器<br/>ChangesetHistoryController.cs"
participant Svc as "服务<br/>ChangesetHistoryService.cs"
participant TFS as "TFS 版本控制服务器"
UI->>Client : "GetChangesetHistoryAsync(sourcePath, startDate, endDate)"
Client->>Ctrl : "POST /api/changesethistory/query"
Ctrl->>Svc : "GetChangesetHistory(TfsUrl, SourcePath, StartDate, EndDate)"
Svc->>TFS : "QueryHistory(path, date range)"
TFS-->>Svc : "Changeset 列表"
Svc-->>Ctrl : "ChangesetInfo 列表按日期降序"
Ctrl-->>Client : "JSON 数组"
Client-->>UI : "返回结果并渲染表格"
```

图表来源
- [ChangesetHistory.razor:188-191](file://TfsTool.Web/Pages/ChangesetHistory.razor#L188-L191)
- [TfsApiClient.cs:68-81](file://TfsTool.Web/Services/TfsApiClient.cs#L68-L81)
- [ChangesetHistoryController.cs:25-31](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L25-L31)
- [ChangesetHistoryService.cs:23-41](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L23-L41)

## 详细组件分析

### API 端点与请求参数
- 端点
  - 方法：POST
  - 路径：api/changesethistory/query
  - 功能：根据项目路径与时间范围查询变更集历史
- 请求体字段
  - TfsUrl：TFS 服务器地址
  - SourcePath：源项目路径
  - StartDate：开始时间（可空，默认 6 个月前）
  - EndDate：结束时间（可空，默认当前时间）
- 响应
  - List<ChangesetInfo>，包含变更集 ID、提交者、提交时间、描述、评审人、Story/BugId
  - 默认按提交时间降序排列

章节来源
- [ChangesetHistoryController.cs:19-37](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L19-L37)
- [ChangesetHistoryController.cs:40-46](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L40-L46)
- [ChangesetHistoryService.cs:12-42](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L12-L42)
- [ChangesetInfo.cs:3-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L3-L16)

### 历史数据存储与查询
- 数据来源
  - 通过 TFS 版本控制服务器的 QueryHistory 接口获取历史变更集
- 时间范围查询
  - 若未提供 StartDate/EndDate，则默认查询最近 6 个月
- 排序
  - 服务层对结果按日期降序排序
- 过滤
  - 当前 API 未提供直接的过滤参数；可在前端进行二次筛选（如按提交者）

章节来源
- [ChangesetHistoryService.cs:44-64](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L44-L64)
- [ChangesetHistoryService.cs:40-42](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L40-L42)
- [ChangesetHistory.razor:110-114](file://TfsTool.Web/Pages/ChangesetHistory.razor#L110-L114)

### 前端使用示例
- 用户操作流程
  - 选择源项目路径
  - 设置开始/结束日期
  - 点击“查询”按钮触发历史记录查询
  - 结果以表格形式展示，支持按提交者筛选
- 关键交互
  - ExecuteQuery 方法组装请求并调用服务
  - 成功后更新页面状态并显示统计信息

章节来源
- [ChangesetHistory.razor:158-215](file://TfsTool.Web/Pages/ChangesetHistory.razor#L158-L215)

### 数据模型与结构
- ChangesetInfo（核心模型）
  - 字段：Id、Submitter、Date、Description、Reviewer、StoryOrBugId、MergeStatus
- 前端请求模型（Web 层）
  - ChangesetHistoryRequest：TfsUrl、SourcePath、StartDate、EndDate
- 响应模型（Web 层）
  - ChangesetInfo：与核心模型一致

章节来源
- [ChangesetInfo.cs:3-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L3-L16)
- [TfsApiClient.cs:97-103](file://TfsTool.Web/Services/TfsApiClient.cs#L97-L103)
- [TfsApiClient.cs:24-32](file://TfsTool.Web/Services/TfsApiClient.cs#L24-L32)

### 变更集状态存储（本地 SQLite）
- 数据库与实体
  - SQLite 文件位于应用目录的 Data/ChangesetStatus.db
  - 实体：ChangesetStatusEntity（含唯一索引组合：ChangesetId+SourceProjectPath+TargetProjectPath）
- 支持的操作
  - 获取或创建状态
  - 更新状态
  - 批量更新状态
  - 按状态查询
  - 统计各状态数量
  - 删除状态记录
- 索引设计
  - Status、UpdatedAt 等常用查询字段建立索引，提升查询效率

```mermaid
erDiagram
CHANGESET_STATUS {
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
CHANGESET_STATUS ||--o{ CHANGESET_STATUS : "唯一约束<br/>ChangesetId+SourceProjectPath+TargetProjectPath"
```

图表来源
- [ChangesetStatusEntity.cs:11-79](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L11-L79)
- [ChangesetStatusService.cs:60-78](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L60-L78)

章节来源
- [ChangesetStatusService.cs:47-85](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L47-L85)
- [ChangesetStatusEntity.cs:23-79](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L23-L79)
- [ChangesetStatusDbContext.cs:74-85](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L74-L85)

### EF Core 版本（可选）
- 使用 Entity Framework Core 管理数据库
- 自动初始化数据库与索引
- 适用于需要托管数据库的部署场景

章节来源
- [ChangesetStatusDbContext.cs:19-31](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L19-L31)
- [ChangesetStatusDbContext.cs:33-86](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L33-L86)

### 状态枚举与名称映射
- ChangesetMergeStatus：Pending、NeedMerge、NoNeedMerge、LaterMerge、ManuallyMerged
- 前端/服务层可通过状态值映射中文名称，便于展示

章节来源
- [ChangesetStatus.cs:6-32](file://TfsTool.ApiService/Models/ChangesetStatus.cs#L6-L32)
- [ChangesetStatusInfo.cs:38-46](file://TfsTool.Core/Models/ChangesetStatusInfo.cs#L38-L46)

### 历史数据保留策略与清理机制
- 当前代码未实现自动清理或保留策略
- 建议在生产环境结合业务需求制定策略（例如：按时间窗口清理旧记录、定期归档等），并在状态服务中增加相应接口

章节来源
- [ChangesetStatusService.cs:47-85](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L47-L85)

### 审计跟踪与变更记录查询示例
- 示例一：查询某项目近 1 个月的历史变更集
  - 步骤：选择源项目路径 → 设置开始/结束日期 → 点击“查询”
  - 结果：表格展示变更集 ID、提交者、评审人、提交时间、描述、Story/BugId
- 示例二：按提交者筛选
  - 在筛选框中输入提交者名称，表格实时过滤显示匹配结果

章节来源
- [ChangesetHistory.razor:158-215](file://TfsTool.Web/Pages/ChangesetHistory.razor#L158-L215)
- [ChangesetHistory.razor:110-114](file://TfsTool.Web/Pages/ChangesetHistory.razor#L110-L114)

## 依赖关系分析
- 前端依赖
  - 通过 TfsApiClient.cs 调用后端 API
  - 读取 appsettings.json 中的 TfsApiServiceUrl 与 TfsUrl
- 后端依赖
  - ChangesetHistoryController 依赖 ChangesetHistoryService
  - ChangesetHistoryService 依赖 TFS 版本控制服务器
  - 状态存储服务依赖 SQLite 或 EF Core 数据库

```mermaid
graph LR
UI["ChangesetHistory.razor"] --> Client["TfsApiClient.cs"]
Client --> Ctrl["ChangesetHistoryController.cs"]
Ctrl --> Svc["ChangesetHistoryService.cs"]
Svc --> TFS["TFS 服务器"]
Svc --> Model["ChangesetInfo.cs"]
Svc2["ChangesetStatusService.cs"] --> SQLite["SQLite 数据库"]
Svc2 --> Enum["ChangesetStatus.cs"]
Svc2 --> DbEntity["ChangesetStatusEntity.cs"]
DbCtx["ChangesetStatusDbContext.cs"] --> DbEntity
```

图表来源
- [ChangesetHistory.razor:188-191](file://TfsTool.Web/Pages/ChangesetHistory.razor#L188-L191)
- [TfsApiClient.cs:68-81](file://TfsTool.Web/Services/TfsApiClient.cs#L68-L81)
- [ChangesetHistoryController.cs:25-31](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L25-L31)
- [ChangesetHistoryService.cs:23-41](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L23-L41)
- [ChangesetStatusService.cs:47-85](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L47-L85)
- [ChangesetStatusDbContext.cs:19-86](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L19-L86)

章节来源
- [appsettings.json:9-11](file://TfsTool.Web/appsettings.json#L9-L11)
- [TfsApiClient.cs:17-24](file://TfsTool.Web/Services/TfsApiClient.cs#L17-L24)

## 性能考量
- 查询范围
  - 默认查询最近 6 个月，建议根据实际业务调整时间范围，避免过长导致性能问题
- 排序
  - 服务端已按日期降序排序，前端可进一步做分页或虚拟滚动优化
- 索引
  - SQLite/EF Core 已为常用查询字段建立索引，有助于提升查询效率
- 并发与事务
  - 批量更新采用事务，确保一致性；建议在高并发场景下考虑重试与锁策略

章节来源
- [ChangesetHistoryService.cs:46-47](file://TfsTool.ApiService/Services/ChangesetHistoryService.cs#L46-L47)
- [ChangesetStatusService.cs:217-277](file://TfsTool.ApiService/Services/ChangesetStatusService.cs#L217-L277)
- [ChangesetStatusDbContext.cs:74-85](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L74-L85)

## 故障排查指南
- 常见问题
  - TFS 地址或项目路径配置错误：检查 appsettings.json 中的 TfsUrl 与项目配置
  - 查询无结果：确认时间范围是否合理，或尝试扩大时间范围
  - 前端报错：查看错误详情面板，关注异常类型与堆栈信息
- 排查步骤
  - 确认 API 服务地址正确（TfsApiServiceUrl）
  - 检查网络连通性与 TFS 服务器状态
  - 在服务端捕获异常并记录日志（控制器已返回 500 错误）

章节来源
- [appsettings.json:9-11](file://TfsTool.Web/appsettings.json#L9-L11)
- [ChangesetHistoryController.cs:33-36](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L33-L36)
- [ChangesetHistory.razor:199-214](file://TfsTool.Web/Pages/ChangesetHistory.razor#L199-L214)

## 结论
历史追踪 API 提供了基于 TFS 的变更集历史查询能力，具备时间范围过滤与排序功能，并通过本地 SQLite 存储实现了变更集合并状态的持久化管理。结合前端筛选与状态统计，可满足日常审计与变更跟踪需求。建议在生产环境中补充数据保留策略与清理机制，并持续优化查询性能与用户体验。

## 附录
- 配置项参考
  - TfsUrl：TFS 服务器地址
  - TfsApiServiceUrl：API 服务地址
  - AvailableProjects：可用项目配置（名称|路径）

章节来源
- [appsettings.json:9-11](file://TfsTool.Web/appsettings.json#L9-L11)