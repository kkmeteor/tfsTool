# 项目管理 API

<cite>
**本文引用的文件**
- [TfsController.cs](file://TfsTool.ApiService/Controllers/TfsController.cs)
- [TfsComparisonService.cs](file://TfsTool.ApiService/Services/TfsComparisonService.cs)
- [ProjectInfo.cs](file://TfsTool.Core/Models/ProjectInfo.cs)
- [TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [TfsComparisonServiceProxy.cs](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs)
- [appsettings.json](file://TfsTool.Web/appsettings.json)
- [Comparison.razor](file://TfsTool.Web/Pages/Comparison.razor)
- [ChangesetHistory.razor](file://TfsTool.Web/Pages/ChangesetHistory.razor)
</cite>

## 目录
1. [简介](#简介)
2. [项目结构](#项目结构)
3. [核心组件](#核心组件)
4. [架构总览](#架构总览)
5. [详细组件分析](#详细组件分析)
6. [依赖关系分析](#依赖关系分析)
7. [性能考虑](#性能考虑)
8. [故障排除指南](#故障排除指南)
9. [结论](#结论)
10. [附录](#附录)

## 简介
本文件为项目管理 API 的接口文档，重点覆盖 GET /api/tfs/projects 端点，详细说明 config 与 tfsUrl 参数的作用、配置要求、项目配置文件格式与映射规则、项目列表的响应格式与数据结构，并提供配置示例、常见配置错误的解决方案，以及如何通过 API 获取可用项目列表以供前端使用。

## 项目结构
该系统由三层组成：
- API 层：提供 REST 接口，负责解析请求参数并返回项目列表。
- 核心层：定义数据模型（如 ProjectInfo），封装业务逻辑。
- Web 前端层：Blazor 应用，通过 HTTP 客户端调用 API 并渲染界面。

```mermaid
graph TB
subgraph "前端(Web)"
WebApp["Blazor 应用<br/>Comparison.razor / ChangesetHistory.razor"]
Proxy["TfsComparisonServiceProxy<br/>调用 API 客户端"]
ApiClient["TfsApiClient<br/>HTTP 客户端"]
end
subgraph "API服务(ApiService)"
Controller["TfsController<br/>路由: api/tfs/*"]
Service["TfsComparisonService<br/>加载项目配置"]
end
subgraph "核心(Core)"
Model["ProjectInfo<br/>显示名/路径"]
end
WebApp --> Proxy
Proxy --> ApiClient
ApiClient --> Controller
Controller --> Service
Service --> Model
```

图表来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)
- [ProjectInfo.cs:3-7](file://TfsTool.Core/Models/ProjectInfo.cs#L3-L7)
- [TfsApiClient.cs:56-66](file://TfsTool.Web/Services/TfsApiClient.cs#L56-L66)
- [TfsComparisonServiceProxy.cs:47-53](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L47-L53)

章节来源
- [TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [ProjectInfo.cs:1-7](file://TfsTool.Core/Models/ProjectInfo.cs#L1-L7)
- [TfsApiClient.cs:1-66](file://TfsTool.Web/Services/TfsApiClient.cs#L1-L66)
- [TfsComparisonServiceProxy.cs:1-73](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L1-L73)

## 核心组件
- TfsController：提供 /api/tfs/projects 端点，接收 config 与 tfsUrl 查询参数，调用服务加载项目列表并返回 JSON。
- TfsComparisonService：实现 LoadProjectsFromConfig 方法，按分号与竖线分隔符解析配置字符串，生成 ProjectInfo 列表。
- ProjectInfo：项目实体，包含 DisplayName（显示名）与 Path（TFS 路径）。
- TfsApiClient：前端 HTTP 客户端，封装 GET /api/tfs/projects 请求。
- TfsComparisonServiceProxy：前端代理，从配置读取 TfsUrl，并调用 API 客户端获取项目列表。
- appsettings.json：包含 TfsUrl 与 AvailableProjects 等配置项。

章节来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)
- [ProjectInfo.cs:3-7](file://TfsTool.Core/Models/ProjectInfo.cs#L3-L7)
- [TfsApiClient.cs:56-66](file://TfsTool.Web/Services/TfsApiClient.cs#L56-L66)
- [TfsComparisonServiceProxy.cs:47-53](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L47-L53)
- [appsettings.json:1-15](file://TfsTool.Web/appsettings.json#L1-L15)

## 架构总览
GET /api/tfs/projects 的调用链如下：

```mermaid
sequenceDiagram
participant Browser as "浏览器/前端"
participant Web as "TfsApiClient"
participant Ctrl as "TfsController"
participant Svc as "TfsComparisonService"
participant Model as "ProjectInfo"
Browser->>Web : "GET /api/tfs/projects?config=...&tfsUrl=..."
Web->>Ctrl : "转发请求"
Ctrl->>Svc : "LoadProjectsFromConfig(config)"
Svc-->>Ctrl : "List<ProjectInfo>"
Ctrl-->>Web : "JSON 响应"
Web-->>Browser : "List<ProjectInfo>"
```

图表来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)
- [TfsApiClient.cs:56-66](file://TfsTool.Web/Services/TfsApiClient.cs#L56-L66)

## 详细组件分析

### GET /api/tfs/projects 端点
- 路由：GET api/tfs/projects
- 查询参数：
  - config：项目配置字符串，用于解析项目列表
  - tfsUrl：TFS 服务器地址（当前端点不直接使用，但可作为前端默认值）
- 处理流程：
  - 控制器接收 config 参数
  - 调用服务 LoadProjectsFromConfig(config)
  - 返回项目列表 JSON
- 异常处理：捕获异常并返回 500 内部错误

章节来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)

### 项目配置文件格式与映射规则
- 配置字符串格式：多条项目配置以分号分隔；每条项目配置由“显示名|TFS 路径”构成，中间用竖线分隔
- 解析规则：
  - 按分号分割得到多个项目片段
  - 对每个片段按竖线分割为两部分：显示名与路径
  - 两端空白字符会被去除
  - 仅当分割结果长度为 2 时才视为有效项目
- 示例（来自配置文件）：
  - 配置项：AvailableProjects
  - 示例值：flight|$/PET-CT Software Project/PET-CT flight;flight plus|$/PET-CT Software Project/PET-CT flight plus;Nova|$/PET-CT Software Project/S2 main
  - 解析后得到三个项目，分别对应不同的显示名与 TFS 路径

章节来源
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)
- [appsettings.json:11](file://TfsTool.Web/appsettings.json#L11)

### 响应数据结构
- 数据类型：数组（List）
- 元素类型：对象（ProjectInfo）
- 字段：
  - displayName：字符串，项目显示名称
  - path：字符串，TFS 项目路径
- 示例（基于解析规则）：
  - [{"displayName":"flight","path":"$/PET-CT Software Project/PET-CT flight"},{"displayName":"flight plus","path":"$/PET-CT Software Project/PET-CT flight plus"},{"displayName":"Nova","path":"$/PET-CT Software Project/S2 main"}]

章节来源
- [ProjectInfo.cs:3-7](file://TfsTool.Core/Models/ProjectInfo.cs#L3-L7)

### 前端集成与使用方式
- 前端通过 TfsApiClient.GetProjectsAsync(config, tfsUrl) 发起请求
- TfsComparisonServiceProxy.LoadProjectsFromConfig(config) 会读取配置中的 TfsUrl 并调用 API
- 前端页面（Comparison.razor、ChangesetHistory.razor）在初始化时从配置读取 AvailableProjects，并调用代理加载项目列表
- 若未设置 TfsUrl，前端会提示警告；若未加载到任何项目，也会提示检查配置

章节来源
- [TfsApiClient.cs:56-66](file://TfsTool.Web/Services/TfsApiClient.cs#L56-L66)
- [TfsComparisonServiceProxy.cs:47-53](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L47-L53)
- [Comparison.razor:269-295](file://TfsTool.Web/Pages/Comparison.razor#L269-L295)
- [ChangesetHistory.razor:120-148](file://TfsTool.Web/Pages/ChangesetHistory.razor#L120-L148)

### 参数作用与配置要求
- config（必填）：项目配置字符串，遵循“显示名|路径;显示名|路径;...”格式
- tfsUrl（可选）：TFS 服务器地址。当前端点不直接使用该参数，但前端通常会从配置读取该值用于其他功能
- 配置文件位置：appsettings.json 中的 AvailableProjects 与 TfsUrl
- 前端读取顺序：Comparison.razor、ChangesetHistory.razor 在初始化时读取 Configuration["AvailableProjects"] 与 Configuration["TfsUrl"]

章节来源
- [TfsController.cs:65-66](file://TfsTool.ApiService/Controllers/TfsController.cs#L65-L66)
- [appsettings.json:9-11](file://TfsTool.Web/appsettings.json#L9-L11)
- [Comparison.razor:270-271](file://TfsTool.Web/Pages/Comparison.razor#L270-L271)
- [ChangesetHistory.razor:124-125](file://TfsTool.Web/Pages/ChangesetHistory.razor#L124-L125)

### 类关系图
```mermaid
classDiagram
class TfsController {
+GetProjects(config, tfsUrl) IHttpActionResult
}
class TfsComparisonService {
+LoadProjectsFromConfig(projectsConfig) ProjectInfo[]
}
class ProjectInfo {
+string displayName
+string path
}
class TfsApiClient {
+GetProjectsAsync(config, tfsUrl) Task~ProjectInfo[]~
}
class TfsComparisonServiceProxy {
+LoadProjectsFromConfig(projectsConfig) Task~ProjectInfo[]~
}
TfsController --> TfsComparisonService : "调用"
TfsComparisonServiceProxy --> TfsApiClient : "调用"
TfsApiClient --> TfsController : "HTTP 请求"
TfsComparisonService --> ProjectInfo : "创建"
```

图表来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)
- [ProjectInfo.cs:3-7](file://TfsTool.Core/Models/ProjectInfo.cs#L3-L7)
- [TfsApiClient.cs:56-66](file://TfsTool.Web/Services/TfsApiClient.cs#L56-L66)
- [TfsComparisonServiceProxy.cs:47-53](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L47-L53)

## 依赖关系分析
- 控制器依赖服务：TfsController 依赖 TfsComparisonService 进行项目配置解析
- 服务依赖模型：TfsComparisonService 返回 ProjectInfo 实体
- 前端依赖客户端：TfsComparisonServiceProxy 通过 TfsApiClient 调用 API
- 配置依赖：前端页面与代理从 appsettings.json 读取 TfsUrl 与 AvailableProjects

```mermaid
graph LR
Controller["TfsController"] --> Service["TfsComparisonService"]
Service --> Model["ProjectInfo"]
Proxy["TfsComparisonServiceProxy"] --> ApiClient["TfsApiClient"]
ApiClient --> Controller
Proxy --> Config["appsettings.json<br/>TfsUrl/AvailableProjects"]
Page1["Comparison.razor"] --> Proxy
Page2["ChangesetHistory.razor"] --> Proxy
```

图表来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)
- [ProjectInfo.cs:3-7](file://TfsTool.Core/Models/ProjectInfo.cs#L3-L7)
- [TfsApiClient.cs:56-66](file://TfsTool.Web/Services/TfsApiClient.cs#L56-L66)
- [TfsComparisonServiceProxy.cs:47-53](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L47-L53)
- [appsettings.json:9-11](file://TfsTool.Web/appsettings.json#L9-L11)
- [Comparison.razor:270-271](file://TfsTool.Web/Pages/Comparison.razor#L270-L271)
- [ChangesetHistory.razor:124-125](file://TfsTool.Web/Pages/ChangesetHistory.razor#L124-L125)

章节来源
- [TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [TfsApiClient.cs:1-66](file://TfsTool.Web/Services/TfsApiClient.cs#L1-L66)
- [TfsComparisonServiceProxy.cs:1-73](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs#L1-L73)
- [appsettings.json:1-15](file://TfsTool.Web/appsettings.json#L1-L15)

## 性能考虑
- 配置解析复杂度：O(n)，其中 n 为项目数量（按分号分割后得到的片段数）
- 建议：
  - 控制项目数量，避免过长的配置字符串
  - 前端缓存项目列表，减少重复请求
  - 合理设置前端轮询或刷新频率

## 故障排除指南
- 常见问题与解决
  - 未设置 TfsUrl：前端页面会在初始化时提示警告。请在 appsettings.json 中正确配置 TfsUrl。
  - 未加载到任何项目：检查 AvailableProjects 是否为空或格式错误。确保使用“显示名|路径;显示名|路径;...”格式。
  - API 返回 500：检查后端异常日志，确认 config 参数是否为空或格式不正确。
  - 前端无法获取项目列表：确认前端代理已正确读取配置并调用 API；检查网络连通性与 CORS 设置。
- 前端提示逻辑参考
  - 初始化阶段：若 TfsUrl 为空，显示警告；若项目列表为空，提示检查 AvailableProjects。
  - 执行比较或查询前：确保已选择有效的项目路径。

章节来源
- [Comparison.razor:273-292](file://TfsTool.Web/Pages/Comparison.razor#L273-L292)
- [ChangesetHistory.razor:127-145](file://TfsTool.Web/Pages/ChangesetHistory.razor#L127-L145)
- [TfsController.cs:72-75](file://TfsTool.ApiService/Controllers/TfsController.cs#L72-L75)

## 结论
GET /api/tfs/projects 端点通过 config 参数提供灵活的项目配置能力，结合 tfsUrl 可满足前端展示与后续 TFS 操作需求。正确的配置格式与健壮的错误提示是保证用户体验的关键。建议在生产环境中对配置进行校验与缓存，并在前端做好异常处理与用户提示。

## 附录

### API 规范
- 方法：GET
- 路径：/api/tfs/projects
- 查询参数：
  - config：项目配置字符串（必填）
  - tfsUrl：TFS 服务器地址（可选）
- 成功响应：200 OK，内容类型：application/json
- 响应体：数组，元素为对象，包含 displayName 与 path 字段

章节来源
- [TfsController.cs:63-76](file://TfsTool.ApiService/Controllers/TfsController.cs#L63-L76)

### 配置示例
- appsettings.json 中的示例键值：
  - TfsUrl：http://10.10.10.63:8080/tfs/DefaultCollection
  - AvailableProjects：flight|$/PET-CT Software Project/PET-CT flight;flight plus|$/PET-CT Software Project/PET-CT flight plus;Nova|$/PET-CT Software Project/S2 main

章节来源
- [appsettings.json:9-11](file://TfsTool.Web/appsettings.json#L9-L11)

### 项目映射规则流程图
```mermaid
flowchart TD
Start(["开始"]) --> ParseConfig["解析 config 字符串"]
ParseConfig --> SplitSemicolon["按分号分割为多个片段"]
SplitSemicolon --> Loop{"遍历每个片段"}
Loop --> |是| SplitPipe["按竖线分割为两部分"]
SplitPipe --> CheckLen{"长度是否为 2？"}
CheckLen --> |是| AddProject["添加到项目列表"]
CheckLen --> |否| Skip["跳过该片段"]
AddProject --> Next["下一个片段"]
Skip --> Next
Next --> Loop
Loop --> |否| Return["返回项目列表"]
Return --> End(["结束"])
```

图表来源
- [TfsComparisonService.cs:116-134](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L116-L134)