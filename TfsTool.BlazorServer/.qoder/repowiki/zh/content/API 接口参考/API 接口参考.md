# API 接口参考

<cite>
**本文引用的文件**
- [TfsTool.ApiService\Controllers\ChangesetHistoryController.cs](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs)
- [TfsTool.ApiService\Controllers\TfsController.cs](file://TfsTool.ApiService/Controllers/TfsController.cs)
- [TfsTool.ApiService\Services\TfsComparisonService.cs](file://TfsTool.ApiService/Services/TfsComparisonService.cs)
- [TfsTool.ApiService\Services\TfsMergeService.cs](file://TfsTool.ApiService/Services/TfsMergeService.cs)
- [TfsTool.ApiService\Models\CompareRequest.cs](file://TfsTool.ApiService/Models/CompareRequest.cs)
- [TfsTool.ApiService\Models\ChangesetStatus.cs](file://TfsTool.ApiService/Models/ChangesetStatus.cs)
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs)
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs)
- [TfsTool.Core\Models\ChangesetInfo.cs](file://TfsTool.Core/Models/ChangesetInfo.cs)
- [TfsTool.Core\Models\CompareResult.cs](file://TfsTool.Core/Models/CompareResult.cs)
- [TfsTool.Core\Services\IChangesetStatusService.cs](file://TfsTool.Core/Services/IChangesetStatusService.cs)
- [TfsTool.Core\Services\ITfsComparisonService.cs](file://TfsTool.Core/Services/ITfsComparisonService.cs)
- [TfsTool.Core\Services\ITfsMergeService.cs](file://TfsTool.Core/Services/ITfsMergeService.cs)
- [TfsTool.Web\Services\TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [TfsTool.Web\Services\TfsComparisonServiceProxy.cs](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs)
- [TfsTool.Web\Services\TfsMergeServiceProxy.cs](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs](file://TfsTool.Web/Services/ChangesetStatusServiceProxy.cs)
- [tfs.http](file://tfs.http)
</cite>

## 目录
1. [简介](#简介)
2. [项目结构](#项目结构)
3. [核心组件](#核心组件)
4. [架构总览](#架构总览)
5. [详细组件分析](#详细组件分析)
6. [依赖关系分析](#依赖关系分析)
7. [性能与可扩展性](#性能与可扩展性)
8. [故障排查指南](#故障排查指南)
9. [结论](#结论)
10. [附录](#附录)

## 简介
本文件为 TfsTool.BlazorServer 的 API 接口参考文档，覆盖以下三大类端点：
- 变更集比较 API：用于对比两个分支/项目的变更集，识别已合并与未合并的变更集。
- 状态管理 API：用于查询、更新、批量更新、删除变更集合并状态，并提供统计与全量列表。
- 合并候选 API：用于查询某源分支到目标分支的合并候选变更集。

文档内容包括：
- 每个端点的 HTTP 方法、URL 模式、请求参数、响应格式与示例
- 认证方式与安全注意事项
- 错误码与常见问题排查
- 使用限制、最佳实践与版本兼容性说明
- Postman/curl 使用示例

## 项目结构
后端采用 ASP.NET Web API（System.Web.Http）实现，按功能划分为控制器、服务层与数据模型；前端 Blazor WebAssembly 通过代理服务调用后端 API。

```mermaid
graph TB
subgraph "后端 API"
C1["ChangesetHistoryController<br/>GET/POST api/changesethistory/*"]
C2["ChangesetStatusController<br/>GET/POST/DELETE api/changesetstatus/*"]
C3["TfsController<br/>GET/POST api/tfs/*"]
S1["TfsComparisonService"]
S2["TfsMergeService"]
D1["ChangesetStatusDbContext<br/>Entity Framework"]
end
subgraph "前端 Web"
W1["TfsApiClient"]
W2["TfsComparisonServiceProxy"]
W3["TfsMergeServiceProxy"]
W4["ChangesetStatusServiceProxy"]
end
C1 --> S1
C2 --> D1
C3 --> S1
C3 --> S2
W1 --> C1
W1 --> C2
W1 --> C3
W2 --> W1
W3 --> W1
W4 --> W1
```

图表来源
- [TfsTool.ApiService\Controllers\ChangesetHistoryController.cs:1-48](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L1-L48)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:1-389](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L389)
- [TfsTool.ApiService\Controllers\TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [TfsTool.ApiService\Services\TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)
- [TfsTool.Web\Services\TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [TfsTool.Web\Services\TfsComparisonServiceProxy.cs](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs)
- [TfsTool.Web\Services\TfsMergeServiceProxy.cs](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs](file://TfsTool.Web/Services/ChangesetStatusServiceProxy.cs)

章节来源
- [TfsTool.ApiService\Controllers\ChangesetHistoryController.cs:1-48](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L1-L48)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:1-389](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L389)
- [TfsTool.ApiService\Controllers\TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)

## 核心组件
- 变更集比较服务：封装 TFS 查询逻辑，返回合并/未合并变更集列表。
- 合并候选服务：查询源到目标分支的合并候选变更集。
- 状态管理服务：基于 Entity Framework 访问数据库，提供 CRUD 与统计能力。
- 前端代理：Web 前端通过代理服务调用后端 API，统一错误处理与重试策略。

章节来源
- [TfsTool.ApiService\Services\TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [TfsTool.ApiService\Services\TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)
- [TfsTool.Web\Services\TfsComparisonServiceProxy.cs](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs)
- [TfsTool.Web\Services\TfsMergeServiceProxy.cs](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs](file://TfsTool.Web/Services/ChangesetStatusServiceProxy.cs)

## 架构总览
后端控制器负责路由与参数绑定，服务层执行业务逻辑，数据层持久化状态；前端通过统一客户端代理访问后端。

```mermaid
sequenceDiagram
participant FE as "前端应用"
participant API as "TfsApiClient"
participant CTRL as "ApiController"
participant SVC as "业务服务/仓储"
participant DB as "数据库"
FE->>API : 调用 API 方法
API->>CTRL : 发送 HTTP 请求
CTRL->>SVC : 调用服务方法
SVC->>DB : 读写数据
DB-->>SVC : 返回结果
SVC-->>CTRL : 返回业务结果
CTRL-->>API : 包装响应
API-->>FE : 返回结果或错误
```

图表来源
- [TfsTool.Web\Services\TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [TfsTool.ApiService\Controllers\TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:1-389](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L389)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [TfsTool.ApiService\Services\TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)

## 详细组件分析

### 变更集比较 API
- 功能：对比源分支与目标分支的变更集，区分已合并与未合并项。
- 端点列表
  - POST /api/tfs/compare
    - 请求体：CompareRequest
      - 字段：TfsUrl、SourceProjectPath、SourceProjectName、TargetProjectPath、TargetProjectName、StartDate、EndDate
    - 响应：CompareResult
      - 字段：Merged（已合并变更集列表）、Unmerged（未合并变更集列表）
    - 示例：见“附录/示例”
  - GET /api/tfs/projects?config={config}&tfsUrl={tfsUrl}
    - 响应：项目信息数组（DisplayName、Path）
  - GET /api/tfs/health
    - 响应：健康检查对象（Status、Time）

章节来源
- [TfsTool.ApiService\Controllers\TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [TfsTool.ApiService\Models\CompareRequest.cs:1-46](file://TfsTool.ApiService/Models/CompareRequest.cs#L1-L46)
- [TfsTool.Core\Models\CompareResult.cs:1-7](file://TfsTool.Core/Models/CompareResult.cs#L1-L7)

### 状态管理 API
- 功能：对变更集合并状态进行增删改查、批量更新、统计与全量导出。
- 端点列表
  - GET /api/changesetstatus/get?changesetId={id}&sourceProjectPath={src}&targetProjectPath={tgt}
    - 响应：包含 Exists、Status、StatusName、StatusEntity 的对象
    - 若无记录，返回默认状态
  - POST /api/changesetstatus/update
    - 请求体：UpdateStatusRequest
      - 字段：ChangesetId、SourceProjectPath、TargetProjectPath、NewStatus、Operator、Remark
    - 响应：包含 Success、Message 的对象
  - POST /api/changesetstatus/batchupdate
    - 请求体：BatchUpdateStatusRequest
      - 字段：ChangesetIds（数组）、SourceProjectPath、TargetProjectPath、NewStatus、Operator、Remark
    - 响应：包含 Success、Data（更新数量）、Message 的对象
  - GET /api/changesetstatus/list?sourceProjectPath={src}&targetProjectPath={tgt}&status={status}
    - 响应：包含 Count、Status、StatusName、Changesets 的对象
  - GET /api/changesetstatus/alllite?sourceProjectPath={src}&targetProjectPath={tgt}
    - 响应：ApiResponse（Success、Data（轻量级列表）、Message）
  - GET /api/changesetstatus/all?sourceProjectPath={src}
    - 响应：包含 TotalCount、GroupedByStatus、AllChangesets 的对象
  - GET /api/changesetstatus/statistics?sourceProjectPath={src}&targetProjectPath={tgt}
    - 响应：包含 Statistics（状态计数字典）、Total 的对象
  - DELETE /api/changesetstatus/delete/{id}
    - 响应：成功时返回 { Success: true, Message: "删除成功" }，否则 404

- 状态枚举（ChangesetMergeStatus）
  - Pending（待处理）
  - NeedMerge（需要合并）
  - NoNeedMerge（不需要合并）
  - LaterMerge（稍后需要合并）
  - ManuallyMerged（已手动合并）

- 数据模型（ChangesetStatusEntity）
  - 字段：Id、ChangesetId、SourceProjectPath、TargetProjectPath、Status、Submitter、Description、CreatedAt、UpdatedAt、Operator、Remark
  - 索引：唯一索引（ChangesetId, SourceProjectPath, TargetProjectPath）、Status 索引、UpdatedAt 索引

章节来源
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:1-389](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L389)
- [TfsTool.ApiService\Models\ChangesetStatus.cs:1-34](file://TfsTool.ApiService/Models/ChangesetStatus.cs#L1-L34)
- [TfsTool.ApiService\Models\ChangesetStatusEntity.cs:1-81](file://TfsTool.ApiService/Models/ChangesetStatusEntity.cs#L1-L81)
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)

### 合并候选 API
- 功能：查询从源路径到目标路径的合并候选变更集。
- 端点列表
  - POST /api/tfs/mergecandidates
    - 请求体：MergeCandidatesRequest
      - 字段：TfsUrl、SourcePath、TargetPath
    - 响应：合并候选变更集列表（包含变更集信息）

章节来源
- [TfsTool.ApiService\Controllers\TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsTool.ApiService\Services\TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [TfsTool.ApiService\Models\CompareRequest.cs:1-46](file://TfsTool.ApiService/Models/CompareRequest.cs#L1-L46)

### 变更历史 API
- 功能：查询指定路径在时间范围内的变更集历史。
- 端点列表
  - POST /api/changesethistory/query
    - 请求体：ChangesetHistoryRequest
      - 字段：TfsUrl、SourcePath、StartDate、EndDate
    - 响应：变更集历史列表（与 CompareResult 中的 ChangesetInfo 结构一致）

章节来源
- [TfsTool.ApiService\Controllers\ChangesetHistoryController.cs:1-48](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L1-L48)
- [TfsTool.Core\Models\ChangesetInfo.cs:1-16](file://TfsTool.Core/Models/ChangesetInfo.cs#L1-L16)

## 依赖关系分析
- 控制器依赖服务层；服务层依赖数据模型与 EF 上下文；前端通过代理服务访问后端。
- 关键依赖链
  - TfsController → TfsComparisonService / TfsMergeService
  - ChangesetStatusController → ChangesetStatusDbContext（通过服务层间接）
  - Web 代理 → ApiController

```mermaid
classDiagram
class TfsController
class ChangesetStatusController
class ChangesetHistoryController
class TfsComparisonService
class TfsMergeService
class ChangesetStatusDbContext
class TfsApiClient
class TfsComparisonServiceProxy
class TfsMergeServiceProxy
class ChangesetStatusServiceProxy
TfsController --> TfsComparisonService : "调用"
TfsController --> TfsMergeService : "调用"
ChangesetStatusController --> ChangesetStatusDbContext : "EF 访问"
TfsComparisonServiceProxy --> TfsApiClient : "调用"
TfsMergeServiceProxy --> TfsApiClient : "调用"
ChangesetStatusServiceProxy --> TfsApiClient : "调用"
TfsApiClient --> TfsController : "HTTP 调用"
TfsApiClient --> ChangesetStatusController : "HTTP 调用"
TfsApiClient --> ChangesetHistoryController : "HTTP 调用"
```

图表来源
- [TfsTool.ApiService\Controllers\TfsController.cs:1-86](file://TfsTool.ApiService/Controllers/TfsController.cs#L1-L86)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:1-389](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L1-L389)
- [TfsTool.ApiService\Controllers\ChangesetHistoryController.cs:1-48](file://TfsTool.ApiService/Controllers/ChangesetHistoryController.cs#L1-L48)
- [TfsTool.ApiService\Services\TfsComparisonService.cs:1-137](file://TfsTool.ApiService/Services/TfsComparisonService.cs#L1-L137)
- [TfsTool.ApiService\Services\TfsMergeService.cs:1-36](file://TfsTool.ApiService/Services/TfsMergeService.cs#L1-L36)
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs:1-101](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L1-L101)
- [TfsTool.Web\Services\TfsApiClient.cs](file://TfsTool.Web/Services/TfsApiClient.cs)
- [TfsTool.Web\Services\TfsComparisonServiceProxy.cs](file://TfsTool.Web/Services/TfsComparisonServiceProxy.cs)
- [TfsTool.Web\Services\TfsMergeServiceProxy.cs](file://TfsTool.Web/Services/TfsMergeServiceProxy.cs)
- [TfsTool.Web\Services\ChangesetStatusServiceProxy.cs](file://TfsTool.Web/Services/ChangesetStatusServiceProxy.cs)

## 性能与可扩展性
- 查询优化
  - ChangesetStatusDbContext 对关键字段建立索引（唯一索引、状态索引、更新时间索引），有助于高频查询与分组统计。
- 并发与事务
  - 批量更新建议在服务层使用事务包裹，避免部分失败导致状态不一致。
- 缓存策略
  - 对于频繁查询的项目列表与健康检查，可在网关或反向代理层增加缓存。
- 超时与重试
  - TFS 查询可能耗时较长，建议在代理层设置合理超时与指数退避重试。
- 分页与限流
  - 全量导出（all、alllite）建议增加分页参数，避免一次性返回过多数据。

章节来源
- [TfsTool.ApiService\Data\ChangesetStatusDbContext.cs:73-86](file://TfsTool.ApiService/Data/ChangesetStatusDbContext.cs#L73-L86)

## 故障排查指南
- 常见错误码
  - 400 Bad Request：参数缺失或非法（如必填字段为空）
  - 404 Not Found：删除状态记录时未找到对应 ID
  - 500 Internal Server Error：服务内部异常
- 常见问题
  - TFS 连接失败：确认 TfsUrl 正确且网络可达；检查 TFS 凭据与权限。
  - 查询无结果：确认项目路径与分支名称正确；检查时间范围是否合理。
  - 批量更新无效：核对 ChangesetIds 数量与格式；确认新状态值合法。
- 日志与监控
  - 服务端异常会返回 500；建议结合应用日志定位具体异常堆栈。

章节来源
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:32-143](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L32-L143)
- [TfsTool.ApiService\Controllers\TfsController.cs:21-83](file://TfsTool.ApiService/Controllers/TfsController.cs#L21-L83)

## 结论
本文档系统梳理了 TfsTool.BlazorServer 的三类核心 API：变更集比较、状态管理与合并候选查询。通过清晰的端点定义、参数说明、响应格式与示例，配合认证与安全建议、错误码与排障指南，帮助开发者快速集成与稳定运行。

## 附录

### 认证与安全
- 当前控制器未显式声明认证中间件；若需启用认证，请在启动配置中添加相应认证中间件（如 JWT、Windows 身份验证等），并在控制器或动作上标注相应特性。
- 建议：
  - 为敏感端点（如批量更新、删除）启用身份认证与授权。
  - 限制请求频率，防止滥用。
  - 对外暴露的 API 应置于受保护的网络区域或使用反向代理进行访问控制。

### 错误码定义
- 200 OK：请求成功
- 400 Bad Request：请求参数缺失或非法
- 404 Not Found：资源不存在（如删除时 ID 不存在）
- 500 Internal Server Error：服务器内部异常

章节来源
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:32-143](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L32-L143)
- [TfsTool.ApiService\Controllers\TfsController.cs:21-83](file://TfsTool.ApiService/Controllers/TfsController.cs#L21-L83)

### 使用限制与最佳实践
- 参数校验：始终校验必填参数，避免空值引发异常。
- 批量操作：建议限制单次批量更新条数，避免数据库压力过大。
- 时间范围：变更集比较与历史查询建议设置合理的时间范围，避免全量扫描。
- 健康检查：定期调用 /api/tfs/health 确认服务可用性。

### API 版本管理与兼容性
- 当前未发现显式的 API 版本号（如 Accept: application/vnd.company.v1+json）。建议在后续版本引入版本控制，以保证向后兼容。
- 兼容性建议：
  - 新增字段时保持向后兼容，旧字段保留。
  - 修改现有字段时通过新增版本端点提供过渡期支持。

### Postman/curl 使用示例
- Postman
  - 导入仓库中的 tfs.http 文件，即可直接使用其中的集合与环境变量进行测试。
- curl
  - 变更集比较
    - curl -X POST "{BASE_URL}/api/tfs/compare" -H "Content-Type: application/json" -d '{"TfsUrl":"...","SourceProjectPath":"...","SourceProjectName":"...","TargetProjectPath":"...","TargetProjectName":"...","StartDate":null,"EndDate":null}'
  - 合并候选
    - curl -X POST "{BASE_URL}/api/tfs/mergecandidates" -H "Content-Type: application/json" -d '{"TfsUrl":"...","SourcePath":"...","TargetPath":"..."}'
  - 获取项目列表
    - curl -X GET "{BASE_URL}/api/tfs/projects?config={config}&tfsUrl={tfsUrl}"
  - 健康检查
    - curl -X GET "{BASE_URL}/api/tfs/health"
  - 获取状态
    - curl -X GET "{BASE_URL}/api/changesetstatus/get?changesetId={id}&sourceProjectPath={src}&targetProjectPath={tgt}"
  - 更新状态
    - curl -X POST "{BASE_URL}/api/changesetstatus/update" -H "Content-Type: application/json" -d '{"ChangesetId":"...","SourceProjectPath":"...","TargetProjectPath":"...","NewStatus":1,"Operator":"...","Remark":"..."}'
  - 批量更新
    - curl -X POST "{BASE_URL}/api/changesetstatus/batchupdate" -H "Content-Type: application/json" -d '{"ChangesetIds":["1","2"],"SourceProjectPath":"...","TargetProjectPath":"...","NewStatus":1,"Operator":"...","Remark":"..."}'
  - 统计
    - curl -X GET "{BASE_URL}/api/changesetstatus/statistics?sourceProjectPath={src}&targetProjectPath={tgt}"
  - 删除
    - curl -X DELETE "{BASE_URL}/api/changesetstatus/delete/{id}"

章节来源
- [tfs.http](file://tfs.http)
- [TfsTool.ApiService\Controllers\TfsController.cs:21-83](file://TfsTool.ApiService/Controllers/TfsController.cs#L21-L83)
- [TfsTool.ApiService\Controllers\ChangesetStatusController.cs:26-325](file://TfsTool.ApiService/Controllers/ChangesetStatusController.cs#L26-L325)