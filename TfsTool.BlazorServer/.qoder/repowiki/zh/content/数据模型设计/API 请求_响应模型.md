# API 请求/响应模型

<cite>
**本文引用的文件**
- [TfsTool.ApiService\Models\CompareRequest.cs](file://TfsTool.ApiService\Models\CompareRequest.cs)
- [TfsTool.ApiService\Controllers\TfsController.cs](file://TfsTool.ApiService\Controllers\TfsController.cs)
- [TfsTool.ApiService\Services\TfsComparisonService.cs](file://TfsTool.ApiService\Services\TfsComparisonService.cs)
- [TfsTool.ApiService\Services\TfsMergeService.cs](file://TfsTool.ApiService\Services\TfsMergeService.cs)
- [TfsTool.Core\Models\StatusResponse.cs](file://TfsTool.Core\Models\StatusResponse.cs)
- [TfsTool.Core\Models\CompareResult.cs](file://TfsTool.Core\Models\CompareResult.cs)
- [TfsTool.Core\Models\ChangesetInfo.cs](file://TfsTool.Core\Models\ChangesetInfo.cs)
- [TfsTool.Core\Models\ChangesetMergeStatus.cs](file://TfsTool.Core\Models\ChangesetMergeStatus.cs)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs](file://TfsTool.ApiService\Controllers\ChangesetStatusController.cs)
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs](file://TfsTool.ApiService\Models\ChangesetStatusEntity.cs)
- [TfsTool.ApiService\Models\ChangesetStatus.cs](file://TfsTool.ApiService\Models\ChangesetStatus.cs)
- [TfsTool.Web\Services\TfsApiClient.cs](file://TfsTool.Web\Services\TfsApiClient.cs)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs)
- [TfsTool.ApiService\Controllers\ChangesetHistoryController.cs](file://TfsTool.ApiService\Controllers\ChangesetHistoryController.cs)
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
本文件聚焦于 TfsTool.BlazorServer 的 API 请求与响应模型，系统性梳理 CompareRequest、StatusResponse、CompareResult、ChangesetInfo、ChangesetMergeStatus 等数据传输对象的设计与用途，明确各请求模型的参数定义、验证规则与使用场景；解释响应模型的数据结构、字段含义与序列化格式；给出完整 API 请求/响应示例与 JSON 结构；说明模型的版本控制与向后兼容策略；提供错误处理模型与异常响应格式；阐述模型在前后端通信中的作用与数据传递机制，并总结最佳实践与性能优化建议。

## 项目结构
围绕 API 模型的关键文件分布如下：
- ApiService 层：定义请求/响应模型、控制器与服务实现，负责与 TFS 交互并返回结果。
- Core 层：定义跨层共享的领域模型（如 ChangesetInfo、CompareResult、StatusResponse、ChangesetMergeStatus）。
- Web 层：定义前端调用的客户端接口与实现，负责序列化/反序列化与 HTTP 通信。

```mermaid
graph TB
subgraph "Web 前端"
W1["TfsApiClient.cs<br/>调用 ApiService"]
W2["ChangesetStatusServiceProxy.cs<br/>变更集状态代理"]
end
subgraph "ApiService 后端"
C1["TfsController.cs<br/>HTTP 控制器"]
S1["TfsComparisonService.cs<br/>比较服务"]
S2["TfsMergeService.cs<br/>合并候选服务"]
E1["ChangesetStatusController.cs<br/>状态管理控制器"]
end
subgraph "模型层"
M1["CompareRequest.cs<br/>请求模型"]
M2["CompareResult.cs<br/>比较结果"]
M3["ChangesetInfo.cs<br/>变更集信息"]
M4["StatusResponse.cs<br/>状态响应"]
M5["ChangesetMergeStatus.cs<br/>状态枚举"]
M6["ChangesetStatusEntity.cs<br/>状态实体"]
end
W1 --> C1
W2 --> E1
C1 --> S1
C1 --> S2
E1 --> M6
S1 --> M2
S2 --> M3
M2 --> M3
M4 --> M3
M5 --> E1
M5 --> S1
```

图表来源
- [TfsTool.Web\Services\TfsApiClient.cs:17-95](file://TfsTool.Web\Services\TfsApiClient.cs#L17-L95)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs:11-228](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs#L11-L228)
- [TfsTool.ApiService\Controllers\TfsController.cs:9-84](file://TfsTool.ApiService\Controllers\TfsController.cs#L9-L84)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:10-136](file://TfsTool.ApiService\Services\TfsComparisonService.cs#L10-L136)
- [TfsTool.ApiService\Services\TfsMergeService.cs:10-35](file://TfsTool.ApiService\Services\TfsMergeService.cs#L10-L35)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:14-343](file://TfsTool.ApiService\Controllers\ChangesetStatusController.cs#L14-L343)
- [TfsTool.ApiService\Models\CompareRequest.cs:6-45](file://TfsTool.ApiService\Models\CompareRequest.cs#L6-L45)
- [TfsTool.Core\Models\CompareResult.cs:3-7](file://TfsTool.Core\Models\CompareResult.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetInfo.cs:3-16](file://TfsTool.Core\Models\ChangesetInfo.cs#L3-L16)
- [TfsTool.Core\Models\StatusResponse.cs:3-7](file://TfsTool.Core\Models\StatusResponse.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetMergeStatus.cs:6-32](file://TfsTool.Core\Models\ChangesetMergeStatus.cs#L6-L32)
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs:11-79](file://TfsTool.ApiService\Models\ChangesetStatusEntity.cs#L11-L79)

章节来源
- [TfsTool.ApiService\Controllers\TfsController.cs:9-84](file://TfsTool.ApiService\Controllers\TfsController.cs#L9-L84)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:14-343](file://TfsTool.ApiService\Controllers\ChangesetStatusController.cs#L14-L343)
- [TfsTool.Web\Services\TfsApiClient.cs:17-95](file://TfsTool.Web\Services\TfsApiClient.cs#L17-L95)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs:11-228](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs#L11-L228)

## 核心组件
本节对关键数据传输对象进行深入解析，涵盖字段定义、验证规则、使用场景与序列化行为。

- CompareRequest（比较请求）
  - 字段定义：TfsUrl、SourceProjectPath、SourceProjectName、TargetProjectPath、TargetProjectName、StartDate、EndDate
  - 验证规则：ApiController 在路由 compare 中未做显式参数校验，但服务层会使用这些字段进行 TFS 查询；建议前端/中间层补充必填校验与格式校验
  - 使用场景：调用比较接口以对比源项目与目标项目之间的变更集是否已合并
  - 序列化格式：JSON 对象，字段名区分大小写，序列化时保持驼峰命名
  - 示例（请求体 JSON）：见“附录”

- CompareResult（比较结果）
  - 字段定义：Merged（已合并变更集列表）、Unmerged（未合并变更集列表），元素类型为 ChangesetInfo
  - 字段含义：按合并状态分类返回变更集集合
  - 序列化格式：JSON 对象，包含两个数组字段
  - 示例（响应 JSON）：见“附录”

- ChangesetInfo（变更集信息）
  - 字段定义：Id、Submitter、Date、Description、Reviewer、StoryOrBugId、MergeStatus（仅 Core 层存在）
  - 字段含义：变更集标识、提交者、日期、描述、评审人、关联故事或缺陷编号、合并状态（本地存储）
  - 序列化格式：JSON 对象，字符串字段为空时可为 null 或空字符串
  - 示例（单条 JSON）：见“附录”

- StatusResponse（状态响应）
  - 字段定义：Success（布尔）、Unmerged（未合并变更集列表）
  - 字段含义：通用响应包装，用于表示操作是否成功以及返回的变更集列表
  - 序列化格式：JSON 对象
  - 示例（响应 JSON）：见“附录”

- ChangesetMergeStatus（合并状态枚举）
  - 枚举值：Pending、NeedMerge、NoNeedMerge、LaterMerge、ManuallyMerged
  - 字段含义：变更集合并状态，用于标记是否需要合并、稍后合并或已手动合并等
  - 序列化格式：整数（枚举值对应的数值）
  - 示例（枚举值映射）：见“附录”

- ChangesetStatusEntity（状态实体）
  - 字段定义：Id、ChangesetId、SourceProjectPath、TargetProjectPath、Status、Submitter、Description、CreatedAt、UpdatedAt、Operator、Remark
  - 字段含义：数据库持久化实体，包含业务元信息与审计字段
  - 约束：部分字段标注 Required 与 MaxLength，确保数据完整性
  - 序列化格式：JSON 对象
  - 示例（实体 JSON）：见“附录”

章节来源
- [TfsTool.ApiService\Models\CompareRequest.cs:6-45](file://TfsTool.ApiService\Models\CompareRequest.cs#L6-L45)
- [TfsTool.Core\Models\CompareResult.cs:3-7](file://TfsTool.Core\Models\CompareResult.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetInfo.cs:3-16](file://TfsTool.Core\Models\ChangesetInfo.cs#L3-L16)
- [TfsTool.Core\Models\StatusResponse.cs:3-7](file://TfsTool.Core\Models\StatusResponse.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetMergeStatus.cs:6-32](file://TfsTool.Core\Models\ChangesetMergeStatus.cs#L6-L32)
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs:11-79](file://TfsTool.ApiService\Models\ChangesetStatusEntity.cs#L11-L79)

## 架构总览
下图展示前后端通信中请求/响应模型的流转与处理链路：

```mermaid
sequenceDiagram
participant FE as "前端 Web 层"
participant API as "ApiService 控制器"
participant SVC as "ApiService 服务"
participant CORE as "Core 模型"
FE->>API : "POST /api/tfs/compare"
API->>SVC : "CompareChangesets(请求参数)"
SVC-->>API : "CompareResult"
API-->>FE : "200 OK + CompareResult(JSON)"
FE->>API : "GET /api/tfs/projects?config=...&tfsUrl=..."
API-->>FE : "200 OK + 项目列表(JSON)"
FE->>API : "POST /api/tfs/mergecandidates"
API->>SVC : "GetMergeCandidateInfos(请求参数)"
SVC-->>API : "List<ChangesetInfo>"
API-->>FE : "200 OK + 列表(JSON)"
```

图表来源
- [TfsTool.ApiService\Controllers\TfsController.cs:21-76](file://TfsTool.ApiService\Controllers\TfsController.cs#L21-L76)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:12-56](file://TfsTool.ApiService\Services\TfsComparisonService.cs#L12-L56)
- [TfsTool.ApiService\Services\TfsMergeService.cs:20-33](file://TfsTool.ApiService\Services\TfsMergeService.cs#L20-L33)
- [TfsTool.Web\Services\TfsApiClient.cs:26-66](file://TfsTool.Web\Services\TfsApiClient.cs#L26-L66)

## 详细组件分析

### CompareRequest 分析
- 设计要点
  - 字段覆盖 TFS 连接地址与项目路径，支持日期范围筛选
  - 支持源/目标项目名称，便于服务层逻辑识别分支关系
- 参数验证
  - 控制器未显式校验，建议在前端或中间层增加非空与格式校验
- 使用场景
  - 用于比较两个项目在指定时间窗口内的变更集合并状态
- 序列化与反序列化
  - 使用 System.Text.Json，默认属性名大小写敏感；前端需保持一致
- 典型流程（序列图）

```mermaid
sequenceDiagram
participant Client as "前端"
participant Ctrl as "TfsController"
participant Svc as "TfsComparisonService"
Client->>Ctrl : "POST /api/tfs/compare"
Ctrl->>Svc : "CompareChangesets(TfsUrl, Source..., Target..., StartDate, EndDate)"
Svc-->>Ctrl : "CompareResult"
Ctrl-->>Client : "200 OK + CompareResult(JSON)"
```

图表来源
- [TfsTool.ApiService\Controllers\TfsController.cs:23-42](file://TfsTool.ApiService\Controllers\TfsController.cs#L23-L42)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:12-56](file://TfsTool.ApiService\Services\TfsComparisonService.cs#L12-L56)

章节来源
- [TfsTool.ApiService\Models\CompareRequest.cs:6-15](file://TfsTool.ApiService\Models\CompareRequest.cs#L6-L15)
- [TfsTool.ApiService\Controllers\TfsController.cs:23-42](file://TfsTool.ApiService\Controllers\TfsController.cs#L23-L42)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:12-56](file://TfsTool.ApiService\Services\TfsComparisonService.cs#L12-L56)

### CompareResult 与 ChangesetInfo 分析
- 数据结构
  - CompareResult 包含 Merged 与 Unmerged 两组 ChangesetInfo
  - ChangesetInfo 描述单个变更集的基本信息与评审/关联信息
- 序列化行为
  - 数组字段为空时可为 null 或空数组，具体取决于序列化配置
- 使用场景
  - 前端根据合并状态对变更集进行分组展示与后续操作

```mermaid
classDiagram
class CompareResult {
+ChangesetInfo[] Merged
+ChangesetInfo[] Unmerged
}
class ChangesetInfo {
+string Id
+string Submitter
+string Date
+string Description
+string Reviewer
+string StoryOrBugId
}
CompareResult --> ChangesetInfo : "包含"
```

图表来源
- [TfsTool.Core\Models\CompareResult.cs:3-7](file://TfsTool.Core\Models\CompareResult.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetInfo.cs:3-16](file://TfsTool.Core\Models\ChangesetInfo.cs#L3-L16)

章节来源
- [TfsTool.Core\Models\CompareResult.cs:3-7](file://TfsTool.Core\Models\CompareResult.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetInfo.cs:3-16](file://TfsTool.Core\Models\ChangesetInfo.cs#L3-L16)

### StatusResponse 与 ChangesetMergeStatus 分析
- StatusResponse
  - 通用响应包装，包含 Success 与 Unmerged 列表
  - 适用于需要统一响应结构的场景
- ChangesetMergeStatus
  - 定义变更集合并状态枚举，用于标记状态与前端显示
  - 建议前后端约定枚举值映射，避免硬编码

```mermaid
classDiagram
class StatusResponse {
+bool Success
+ChangesetInfo[] Unmerged
}
class ChangesetMergeStatus {
<<enumeration>>
Pending
NeedMerge
NoNeedMerge
LaterMerge
ManuallyMerged
}
StatusResponse --> ChangesetInfo : "包含"
ChangesetInfo --> ChangesetMergeStatus : "使用"
```

图表来源
- [TfsTool.Core\Models\StatusResponse.cs:3-7](file://TfsTool.Core\Models\StatusResponse.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetMergeStatus.cs:6-32](file://TfsTool.Core\Models\ChangesetMergeStatus.cs#L6-L32)
- [TfsTool.Core\Models\ChangesetInfo.cs:15-16](file://TfsTool.Core\Models\ChangesetInfo.cs#L15-L16)

章节来源
- [TfsTool.Core\Models\StatusResponse.cs:3-7](file://TfsTool.Core\Models\StatusResponse.cs#L3-L7)
- [TfsTool.Core\Models\ChangesetMergeStatus.cs:6-32](file://TfsTool.Core\Models\ChangesetMergeStatus.cs#L6-L32)

### 变更集状态管理 API（ChangesetStatusController）
- 功能概览
  - 获取状态、更新状态、批量更新、按状态查询、全量查询、统计、删除
  - 控制器内部对关键参数进行非空校验，返回 400 Bad Request
- 响应包装
  - 控制器自定义 ApiResponse 包装响应，包含 Success、Data、Message
  - 前端代理 ChangesetStatusServiceProxy 读取 ApiResponse<T> 并提取 Data

```mermaid
sequenceDiagram
participant FE as "前端代理"
participant CTRL as "ChangesetStatusController"
participant SVC as "状态服务"
FE->>CTRL : "GET /api/changesetstatus/get?...&...&..."
CTRL->>SVC : "GetStatus(...)"
SVC-->>CTRL : "ChangesetStatusInfo 或 null"
CTRL-->>FE : "200 OK + ApiResponse<ChangesetStatusInfo>"
FE->>CTRL : "POST /api/changesetstatus/update"
CTRL->>SVC : "UpdateStatus(...)"
SVC-->>CTRL : "bool"
CTRL-->>FE : "200 OK + ApiResponse<bool>"
```

图表来源
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:28-104](file://TfsTool.ApiService\Controllers\ChangesetStatusController.cs#L28-L104)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs:23-81](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs#L23-L81)

章节来源
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:28-104](file://TfsTool.ApiService\Controllers\ChangesetStatusController.cs#L28-L104)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs:23-81](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs#L23-L81)

### 数据库实体 ChangesetStatusEntity
- 设计要点
  - 主键自增、必填字段与长度限制，确保数据一致性
  - 包含审计字段（创建/更新时间）与操作人/备注
- 使用场景
  - 后端持久化变更集状态，供状态管理 API 使用

```mermaid
erDiagram
CHANGESET_STATUS_ENTITY {
int Id PK
string ChangesetId
string SourceProjectPath
string TargetProjectPath
enum Status
string Submitter
string Description
datetime CreatedAt
datetime UpdatedAt
string Operator
string Remark
}
```

图表来源
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs:11-79](file://TfsTool.ApiService\Models\ChangesetStatusEntity.cs#L11-L79)

章节来源
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs:11-79](file://TfsTool.ApiService\Models\ChangesetStatusEntity.cs#L11-L79)

## 依赖关系分析
- 模型依赖
  - ApiService 的 CompareRequest 与 MergeCandidatesRequest 与 Core 的 ChangesetInfo、CompareResult 存在差异，需注意序列化兼容性
  - ChangesetMergeStatus 在 Core 与 ApiService 中重复定义，建议统一到 Core 层并在 ApiService 引用
- 控制器依赖
  - TfsController 依赖 TfsComparisonService 与 TfsMergeService
  - ChangesetStatusController 依赖 ChangesetStatusService（由 Web 层代理调用）
- 前后端依赖
  - Web 层通过 TfsApiClient 与 ChangesetStatusServiceProxy 调用后端 API，统一使用 System.Text.Json

```mermaid
graph LR
M1["ApiService.Models<br/>CompareRequest/MergeCandidatesRequest"] --> C1["TfsController"]
M2["Core.Models<br/>CompareResult/ChangesetInfo"] --> C1
C1 --> S1["TfsComparisonService"]
C1 --> S2["TfsMergeService"]
P1["Web.Services<br/>TfsApiClient"] --> C1
P2["Web.Services<br/>ChangesetStatusServiceProxy"] --> C2["ChangesetStatusController"]
S1 --> M2
S2 --> M2
```

图表来源
- [TfsTool.ApiService\Controllers\TfsController.cs:9-84](file://TfsTool.ApiService\Controllers\TfsController.cs#L9-L84)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:10-136](file://TfsTool.ApiService\Services\TfsComparisonService.cs#L10-L136)
- [TfsTool.ApiService\Services\TfsMergeService.cs:10-35](file://TfsTool.ApiService\Services\TfsMergeService.cs#L10-L35)
- [TfsTool.Web\Services\TfsApiClient.cs:17-95](file://TfsTool.Web\Services\TfsApiClient.cs#L17-L95)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs:11-228](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs#L11-L228)

章节来源
- [TfsTool.ApiService\Controllers\TfsController.cs:9-84](file://TfsTool.ApiService\Controllers\TfsController.cs#L9-L84)
- [TfsTool.Web\Services\TfsApiClient.cs:17-95](file://TfsTool.Web\Services\TfsApiClient.cs#L17-L95)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs:11-228](file://TfsTool.Web\Services\ChangesetStatusServiceProxy.cs#L11-L228)

## 性能考量
- 序列化性能
  - 使用 System.Text.Json，默认配置即可满足大多数场景；若字段较多，可考虑自定义 JsonSerializerOptions 以减少反射开销
- 网络与并发
  - 前端代理对每个 API 调用独立发起请求；对于批量操作（如批量更新状态），建议后端提供批处理接口以减少往返次数
- 数据量控制
  - 大列表返回时建议分页或按状态分组返回，避免一次性传输过多数据
- 缓存策略
  - 对于只读数据（如项目列表、状态统计），可在前端缓存并设置合理的过期时间

## 故障排查指南
- 常见错误与响应
  - 参数为空：控制器对关键参数进行非空校验，返回 400 Bad Request
  - 服务器异常：捕获异常并返回 500 InternalServerError
  - 健康检查：/api/tfs/health 返回健康状态
- 排查步骤
  - 检查请求体 JSON 结构与字段名大小写
  - 确认 TFS 地址、项目路径与日期范围有效
  - 查看后端日志定位异常堆栈
- 建议
  - 统一错误响应格式，便于前端统一处理
  - 对外部依赖（TFS）增加超时与重试策略

章节来源
- [TfsTool.ApiService\Controllers\TfsController.cs:23-42](file://TfsTool.ApiService\Controllers\TfsController.cs#L23-L42)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:33-65](file://TfsTool.ApiService\Controllers\ChangesetStatusController.cs#L33-L65)

## 结论
本文系统梳理了 TfsTool.BlazorServer 的 API 请求/响应模型，明确了 CompareRequest、CompareResult、ChangesetInfo、StatusResponse、ChangesetMergeStatus 等关键对象的设计与用途，并结合前后端通信链路给出了序列化、验证、错误处理与性能优化建议。建议后续工作包括统一枚举定义、完善参数校验、引入统一错误响应与版本控制策略，以提升系统的稳定性与可维护性。

## 附录

### API 请求/响应示例与 JSON 格式
- 比较请求（POST /api/tfs/compare）
  - 请求体 JSON
    {
      "tfsUrl": "https://example.visualstudio.com",
      "sourceProjectPath": "$/ProjectA/Main",
      "sourceProjectName": "ProjectA",
      "targetProjectPath": "$/ProjectB/Main",
      "targetProjectName": "ProjectB",
      "startDate": "2024-01-01T00:00:00Z",
      "endDate": "2024-12-31T23:59:59Z"
    }
  - 响应 JSON
    {
      "merged": [
        {
          "id": "12345",
          "submitter": "Alice",
          "date": "2024-06-10 14:30",
          "description": "修复登录问题",
          "reviewer": "Bob",
          "storyOrBugId": "STORY-1001"
        }
      ],
      "unmerged": []
    }

- 合并候选请求（POST /api/tfs/mergecandidates）
  - 请求体 JSON
    {
      "tfsUrl": "https://example.visualstudio.com",
      "sourcePath": "$/ProjectA/Branch",
      "targetPath": "$/ProjectB/Main"
    }
  - 响应 JSON
    [
      {
        "id": "12346",
        "submitter": "Charlie",
        "date": "2024-06-11 09:15",
        "description": "新增功能模块",
        "reviewer": "David",
        "storyOrBugId": "TASK-2002"
      }
    ]

- 项目列表请求（GET /api/tfs/projects?config=...&tfsUrl=...）
  - 响应 JSON
    [
      {
        "displayName": "Project A",
        "path": "$/ProjectA/Main"
      },
      {
        "displayName": "Project B",
        "path": "$/ProjectB/Main"
      }
    ]

- 变更集状态获取（GET /api/changesetstatus/get?changesetId=...&sourceProjectPath=...&targetProjectPath=...）
  - 响应 JSON
    {
      "success": true,
      "data": {
        "id": 1,
        "changesetId": "12345",
        "sourceProjectPath": "$/ProjectA/Main",
        "targetProjectPath": "$/ProjectB/Main",
        "status": 1,
        "statusName": "需要合并",
        "submitter": "Alice",
        "description": "修复登录问题",
        "createdAt": "2024-06-10T14:30:00Z",
        "updatedAt": "2024-06-12T10:00:00Z",
        "operator": "Admin",
        "remark": "等待合并"
      },
      "message": "获取成功"
    }

- 更新状态请求（POST /api/changesetstatus/update）
  - 请求体 JSON
    {
      "changesetId": "12345",
      "sourceProjectPath": "$/ProjectA/Main",
      "targetProjectPath": "$/ProjectB/Main",
      "newStatus": 2,
      "operator": "Admin",
      "remark": "无需合并"
    }
  - 响应 JSON
    {
      "success": true,
      "data": true,
      "message": "变更集 12345 状态已更新为: 不需要合并"
    }

- 批量更新状态请求（POST /api/changesetstatus/batchupdate）
  - 请求体 JSON
    {
      "changesetIds": ["12345", "12346"],
      "sourceProjectPath": "$/ProjectA/Main",
      "targetProjectPath": "$/ProjectB/Main",
      "newStatus": 3,
      "operator": "Admin",
      "remark": "稍后需要合并"
    }
  - 响应 JSON
    {
      "success": true,
      "data": 2,
      "message": "成功更新 2 个变更集状态为: 稍后需要合并"
    }

- 统计信息请求（GET /api/changesetstatus/statistics?sourceProjectPath=...&targetProjectPath=...）
  - 响应 JSON
    {
      "statistics": {
        "1": {
          "statusName": "需要合并",
          "count": 5
        },
        "2": {
          "statusName": "不需要合并",
          "count": 3
        }
      },
      "total": 8
    }

- 健康检查（GET /api/tfs/health）
  - 响应 JSON
    {
      "status": "Healthy",
      "time": "2024-12-01T10:00:00Z"
    }

### 版本控制与向后兼容策略
- 建议
  - 采用语义化版本号管理 API 版本（如 /api/v1/...）
  - 对新增字段使用可选属性，避免破坏旧客户端
  - 对枚举值扩展采用向后兼容映射，避免客户端解析失败
  - 保留旧接口一段时间并发出弃用警告，逐步迁移

### 错误处理模型与异常响应格式
- 常见状态码
  - 200 OK：成功
  - 400 Bad Request：参数无效或缺失
  - 500 Internal Server Error：服务器异常
- 建议的统一错误响应结构
  - {
      "success": false,
      "message": "错误描述",
      "errorCode": "错误码（可选）",
      "data": null
    }

### 模型使用的最佳实践与性能优化建议
- 最佳实践
  - 明确职责分离：ApiService 仅负责与 TFS 交互与响应封装；Web 层负责调用与 UI 适配
  - 统一命名规范：前后端字段命名保持一致，避免大小写与驼峰差异导致的解析失败
  - 参数校验前置：在前端或中间层进行基础校验，减少无效请求
  - 错误统一处理：定义统一的错误响应格式，便于前端统一提示
- 性能优化
  - 批量操作：优先使用批量接口减少网络往返
  - 分页与过滤：对大列表进行分页与条件过滤
  - 缓存策略：对只读数据进行缓存，设置合理过期时间
  - 序列化优化：针对高频对象定制 JsonSerializerOptions，减少反射与字符串处理开销