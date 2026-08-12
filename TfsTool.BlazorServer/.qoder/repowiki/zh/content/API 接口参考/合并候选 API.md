# 合并候选 API

<cite>
**本文档引用的文件**
- [TfsController.cs](file://TfsTool.ApiService/Controllers/TfsController.cs)
- [TfsMergeService.cs](file://TfsTool.ApiService/Services/TfsMergeService.cs)
- [CompareRequest.cs](file://TfsTool.ApiService/Models/CompareRequest.cs)
- [ChangesetInfo.cs](file://TfsTool.Core/Models/ChangesetInfo.cs)
- [ChangesetMergeStatus.cs](file://TfsTool.Core/Models/ChangesetMergeStatus.cs)
- [MergeCandidates.razor](file://TfsTool.Web/Pages/MergeCandidates.razor)
- [TfsMergeServiceProxy.cs](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs)
- [TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [ITfsMergeService.cs](file://TfsTool.Core/Services/ITfsMergeService.cs)
- [appsettings.json](file://TfsTool.Web/appsettings.json)
</cite>

## 目录
1. [简介](#简介)
2. [项目结构](#项目结构)
3. [核心组件](#核心组件)
4. [架构概览](#架构概览)
5. [详细组件分析](#详细组件分析)
6. [依赖关系分析](#依赖关系分析)
7. [性能考虑](#性能考虑)
8. [故障排除指南](#故障排除指南)
9. [结论](#结论)

## 简介

本文档详细介绍了 TFS（Team Foundation Server）合并候选 API 的完整规范，重点针对 `POST /api/tfs/mergecandidates` 端点。该 API 允许用户查询指定源路径和目标路径之间的合并候选变更集列表，为版本控制合并操作提供智能化支持。

该系统采用分层架构设计，包含 Web 前端 Blazor 应用、API 服务层和 TFS 版本控制集成层，提供了完整的变更集合并状态管理功能。

## 项目结构

系统采用多层架构设计，主要分为以下层次：

```mermaid
graph TB
subgraph "前端层"
WebApp[TfsTool.Web<br/>Blazor 应用]
MergePage[MergeCandidates 页面]
ProxyService[TfsMergeServiceProxy]
end
subgraph "API 层"
ApiService[TfsTool.ApiService<br/>Web API]
TfsController[TfsController]
MergeService[TfsMergeService]
end
subgraph "服务层"
CoreModels[TfsTool.Core<br/>核心模型]
ITfsService[ITfsMergeService 接口]
end
subgraph "外部系统"
TFS[TFS 服务器]
VCS[Version Control Server]
end
WebApp --> MergePage
WebApp --> ProxyService
ProxyService --> ApiService
ApiService --> TfsController
ApiService --> MergeService
MergeService --> CoreModels
MergeService --> ITfsService
ITfsService --> TFS
TFS --> VCS
```

**图表来源**
- [TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [MergeCandidates.razor:1-142](file://TfsTool.Web/Pages/MergeCandidates.razor#L1-L142)

**章节来源**
- [TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [MergeCandidates.razor:1-142](file://TfsTool.Web/Pages/MergeCandidates.razor#L1-L142)

## 核心组件

### API 控制器层

TfsController 提供了多个 REST API 端点，其中合并候选 API 是核心功能之一：

- **端点**: `POST /api/tfs/mergecandidates`
- **功能**: 查询指定路径间的合并候选变更集
- **认证**: 无特殊认证要求
- **内容类型**: application/json

### 服务层

TfsMergeService 负责与 TFS 版本控制系统交互：

- 使用 Microsoft.TeamFoundation.VersionControl.Client
- 调用 GetMergeCandidates 方法获取候选变更集
- 支持递归搜索（RecursionType.Full）

### 数据模型层

系统定义了多种数据模型来表示变更集信息：

- **ChangesetInfo**: 变更集基本信息
- **MergeCandidatesRequest**: API 请求参数模型
- **ChangesetMergeStatus**: 变更集合并状态枚举

**章节来源**
- [TfsController.cs:44-61](file://TfsTool.ApiService/Controllers/TfsController.cs#L44-L61)
- [TfsMergeService.cs:10-35](file://TfsTool.ApiService/Services/TfsMergeService.cs#L10-L35)
- [ChangesetInfo.cs:1-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L1-L16)

## 架构概览

系统采用典型的三层架构模式，实现了清晰的关注点分离：

```mermaid
sequenceDiagram
participant Client as 客户端应用
participant WebProxy as Web 代理层
participant API as API 控制器
participant Service as 合并服务
participant TFS as TFS 服务器
Client->>WebProxy : POST /api/tfs/mergecandidates
WebProxy->>API : 转发请求
API->>Service : GetMergeCandidateInfos()
Service->>TFS : GetMergeCandidates()
TFS-->>Service : 合并候选列表
Service->>Service : 转换为 ChangesetInfo
Service-->>API : 返回变更集信息
API-->>WebProxy : JSON 响应
WebProxy-->>Client : 合并候选列表
Note over Client,TFS : 整个过程保持异步非阻塞
```

**图表来源**
- [TfsController.cs:44-61](file://TfsTool.ApiService/Controllers/TfsController.cs#L44-L61)
- [TfsMergeService.cs:20-33](file://TfsTool.ApiService/Services/TfsMergeService.cs#L20-L33)
- [TfsMergeServiceProxy.cs:17-27](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs#L17-L27)

## 详细组件分析

### API 端点规范

#### 端点定义
- **方法**: POST
- **路径**: `/api/tfs/mergecandidates`
- **请求头**: `Content-Type: application/json`
- **响应类型**: JSON 数组

#### 请求参数

| 参数名 | 类型 | 必填 | 描述 | 示例 |
|--------|------|------|------|------|
| TfsUrl | string | 是 | TFS 服务器 URL | `"http://10.10.10.63:8080/tfs/DefaultCollection"` |
| SourcePath | string | 是 | 源路径 | `"$/PET-CT Software Project/PET-CT flight"` |
| TargetPath | string | 是 | 目标路径 | `"$/PET-CT Software Project/S2 main"` |

#### 响应格式

响应返回一个 JSON 数组，每个元素包含以下字段：

| 字段名 | 类型 | 描述 | 示例值 |
|--------|------|------|--------|
| Id | string | 变更集 ID | `"12345"` |
| Submitter | string | 提交者名称 | `"张三"` |
| Date | string | 提交日期时间 | `"2024-01-15 14:30"` |
| Description | string | 变更描述 | `"修复登录页面样式问题"` |
| Reviewer | string | 评审者 | `"李四"` |
| StoryOrBugId | string | 故事或缺陷 ID | `"BUG-001"` |
| MergeStatus | enum | 合并状态 | `Pending` |

#### 合并状态枚举

| 状态值 | 描述 | 用途 |
|--------|------|------|
| Pending | 待处理 | 默认状态，尚未评估 |
| NeedMerge | 需要合并 | 建议立即合并 |
| NoNeedMerge | 不需要合并 | 已经合并或不需要 |
| LaterMerge | 稍后需要合并 | 可以延后处理 |
| ManuallyMerged | 已手动合并 | 通过其他方式已合并 |

### 数据转换流程

系统在获取 TFS 原始数据后，会进行智能转换：

```mermaid
flowchart TD
Start([开始]) --> GetCandidates["调用 GetMergeCandidates()"]
GetCandidates --> ParseData["解析 TFS 原始数据"]
ParseData --> ExtractFields["提取关键字段"]
ExtractFields --> FormatDate["格式化日期时间"]
FormatDate --> HandleNulls["处理空值"]
HandleNulls --> AddStatus["添加默认状态"]
AddStatus --> SortResults["按时间倒序排序"]
SortResults --> ReturnResults["返回结果"]
ReturnResults --> End([结束])
GetCandidates --> ErrorCheck{"发生错误?"}
ErrorCheck --> |是| HandleError["抛出异常"]
ErrorCheck --> |否| Continue["继续处理"]
HandleError --> End
Continue --> ParseData
```

**图表来源**
- [TfsMergeService.cs:20-33](file://TfsTool.ApiService/Services/TfsMergeService.cs#L20-L33)

### 错误处理机制

系统实现了多层次的错误处理：

```mermaid
classDiagram
class TfsController {
+GetMergeCandidates(request) IHttpActionResult
-try/catch 包装
-InternalServerError(ex)
}
class TfsMergeService {
+GetMergeCandidates(tfsUrl, sourcePath, targetPath) MergeCandidate[]
+GetMergeCandidateInfos(tfsUrl, sourcePath, targetPath) ChangesetInfo[]
}
class MergeCandidatesRequest {
+string TfsUrl
+string SourcePath
+string TargetPath
}
class ChangesetInfo {
+string Id
+string Submitter
+string Date
+string Description
+string Reviewer
+string StoryOrBugId
+ChangesetMergeStatus MergeStatus
}
TfsController --> TfsMergeService : 使用
TfsController --> MergeCandidatesRequest : 接收
TfsMergeService --> ChangesetInfo : 返回
```

**图表来源**
- [TfsController.cs:44-61](file://TfsTool.ApiService/Controllers/TfsController.cs#L44-L61)
- [TfsMergeService.cs:10-35](file://TfsTool.ApiService/Services/TfsMergeService.cs#L10-L35)
- [CompareRequest.cs:17-22](file://TfsTool.ApiService/Models/CompareRequest.cs#L17-L22)

**章节来源**
- [TfsController.cs:44-61](file://TfsTool.ApiService/Controllers/TfsController.cs#L44-L61)
- [TfsMergeService.cs:20-33](file://TfsTool.ApiService/Services/TfsMergeService.cs#L20-L33)
- [ChangesetMergeStatus.cs:1-34](file://TfsTool.Core/Models/ChangesetMergeStatus.cs#L1-L34)

## 依赖关系分析

系统各组件之间的依赖关系如下：

```mermaid
graph LR
subgraph "Web 应用层"
MergePage[MergeCandidates 页面]
ProxyService[TfsMergeServiceProxy]
ApiClient[TfsApiClient]
end
subgraph "API 服务层"
TfsController[TfsController]
MergeService[TfsMergeService]
end
subgraph "核心模型层"
ChangesetInfo[ChangesetInfo]
MergeCandidatesRequest[MergeCandidatesRequest]
ChangesetMergeStatus[ChangesetMergeStatus]
end
subgraph "外部依赖"
TFSClient[Microsoft.TeamFoundation]
SystemNet[System.Text.Json]
end
MergePage --> ProxyService
ProxyService --> ApiClient
ApiClient --> TfsController
TfsController --> MergeService
MergeService --> ChangesetInfo
MergeService --> MergeCandidatesRequest
MergeService --> ChangesetMergeStatus
MergeService --> TFSClient
ApiClient --> SystemNet
```

**图表来源**
- [TfsMergeServiceProxy.cs:1-30](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs#L1-L30)
- [TfsApiClient.cs:1-123](file://TfsTool.Web/Services/TfsApiClient.cs#L1-L123)
- [TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)

**章节来源**
- [TfsMergeServiceProxy.cs:1-30](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs#L1-L30)
- [TfsApiClient.cs:1-123](file://TfsTool.Web/Services/TfsApiClient.cs#L1-L123)
- [TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)

## 性能考虑

### 查询优化策略

1. **异步处理**: 所有 API 调用都采用异步模式，避免阻塞线程
2. **数据缓存**: 前端实现加载状态管理，减少重复请求
3. **批量处理**: 支持一次性查询多个路径组合

### 内存管理

- 使用 LINQ 查询操作符进行延迟执行
- 及时释放 TFS 连接资源
- 合理的内存分配策略

### 网络优化

- JSON 序列化配置优化
- 连接池复用
- 超时和重试机制

## 故障排除指南

### 常见错误及解决方案

| 错误类型 | 可能原因 | 解决方案 |
|----------|----------|----------|
| TFS 连接失败 | 网络不可达或凭据错误 | 检查 TfsUrl 配置和网络连接 |
| 路径不存在 | 源路径或目标路径错误 | 验证 TFS 路径有效性 |
| 权限不足 | 用户缺少访问权限 | 检查 TFS 用户权限设置 |
| 超时错误 | TFS 服务器负载过高 | 增加超时时间或稍后重试 |

### 调试建议

1. **启用详细日志**: 在 appsettings.json 中调整日志级别
2. **检查网络连接**: 确保能够访问 TFS 服务器
3. **验证路径格式**: 确保 TFS 路径使用正确的格式
4. **监控 API 响应**: 检查 HTTP 状态码和响应内容

### 配置检查清单

- TfsUrl: 确认 TFS 服务器地址正确
- AvailableProjects: 确认项目路径配置完整
- 网络连通性: 测试从应用服务器到 TFS 的连接

**章节来源**
- [MergeCandidates.razor:102-140](file://TfsTool.Web/Pages/MergeCandidates.razor#L102-L140)
- [appsettings.json:1-15](file://TfsTool.Web/appsettings.json#L1-L15)

## 结论

合并候选 API 提供了一个完整、可靠的变更集合并查询解决方案。通过清晰的分层架构设计、完善的错误处理机制和灵活的配置选项，该系统能够有效支持团队的版本控制合并工作流。

系统的主要优势包括：
- **易用性**: 简洁的 API 设计和直观的前端界面
- **可靠性**: 多层错误处理和状态管理
- **可扩展性**: 模块化的架构便于功能扩展
- **性能**: 异步处理和合理的资源管理

未来可以考虑的功能增强包括：支持批量查询、增加筛选条件、提供导出功能等。