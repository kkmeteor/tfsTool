# Angular 前端重写 TfsTool.Web

## 背景

现有 TfsTool.Web 是 Blazor Server 应用（端口5000），需新增一个 Angular 前端项目重写全部功能，端口 5001，复用现有 ApiService 后端（端口9000）。

## 功能范围（对应现有4个页面）

1. **首页** - 功能卡片导航（变更集比较、变更集历史、合并候选）
2. **变更集比较** `/comparison` - 源/目标项目选择、日期范围、执行比较、Tab切换已合并/未合并、单行状态修改、批量状态处理、提交者/状态筛选、钉钉通知
3. **变更集历史** `/changesethistory` - 项目选择、日期范围查询、提交者筛选
4. **合并候选** `/mergecandidates` - 源/目标项目选择、查询合并候选列表

## 后端 API 端点（已有，直接调用）

| 端点 | 方法 | 用途 |
|------|------|------|
| `api/tfs/comparewithstatus` | POST | 比较变更集（含本地状态合并） |
| `api/tfs/mergecandidates` | POST | 获取合并候选 |
| `api/changesethistory/query` | POST | 查询变更集历史 |
| `api/changesetstatus/update` | POST | 更新单个状态 |
| `api/changesetstatus/batchupdate` | POST | 批量更新状态 |
| `api/tfs/projects` | GET | 获取项目列表（需从配置加载） |

注意：项目列表目前通过 `api/tfs/projects?config=...&tfsUrl=...` 获取，需要 ApiService 新增一个直接返回项目配置的端点，或者 Angular 前端通过环境变量配置 AvailableProjects。推荐方案：在 ApiService 中新增 `api/config/projects` 端点返回项目列表。

## 技术选型

- **框架**: Angular 19 (Standalone Components, Signals)
- **UI 组件库**: Angular Material（与现有 MudBlazor 功能对等）
- **构建工具**: Angular CLI (Vite/esbuild)
- **HTTP**: Angular HttpClient
- **端口**: 5001

## Task 1: 初始化 Angular 项目

在 `d:\CODE\Tools\TfsTool.BlazorServer\TfsTool.Web.Angular\` 目录下创建 Angular 项目：

```bash
ng new tfs-web --style=scss --routing --ssr=false
```

配置 `angular.json` 中 dev server 端口为 5001。

配置 `proxy.conf.json` 将 `/api` 请求代理到 `http://localhost:9000`。

## Task 2: 新增 ApiService 项目配置端点

在 `TfsTool.ApiService/Controllers/` 中新增 `ConfigController.cs`，提供 `GET api/config/projects` 端点，读取 `AvailableProjects` 配置并返回 `ProjectInfo[]`，避免前端硬编码项目配置。

文件: `TfsTool.ApiService/Controllers/ConfigController.cs`

## Task 3: 创建核心模型和服务

- `src/app/models/changeset-info.model.ts` - ChangesetInfo、ChangesetMergeStatus 枚举
- `src/app/models/project-info.model.ts` - ProjectInfo
- `src/app/models/compare-result.model.ts` - CompareResult
- `src/app/services/api.service.ts` - 统一封装所有后端 API 调用
- `src/app/services/notification.service.ts` - 钉钉通知（需后端代理或直接在 ApiService 中新增端点）
- `src/app/services/config.service.ts` - 加载项目配置

## Task 4: 创建布局和导航

- `src/app/app.component.ts` - 根组件，包含 Material toolbar + sidenav 导航
- 导航项：首页、变更集比较、变更集历史记录、合并候选
- 全局样式：Material theme

## Task 5: 实现首页组件

- `src/app/pages/home/home.component.ts`
- 3个 Material Card 对应现有功能入口

## Task 6: 实现变更集比较页面

- `src/app/pages/comparison/comparison.component.ts`
- 功能：源/目标项目下拉框、日期选择器、执行比较按钮、钉钉通知按钮
- Material Tabs：已合并/未合并两个 Tab
- 每个 Tab 内：提交者多选筛选、状态多选筛选、清除筛选按钮
- Material Table：行内状态下拉修改（单行）、多选复选框、批量处理按钮
- 批量处理 Dialog：选择目标状态后调用 batchupdate API

## Task 7: 实现变更集历史页面

- `src/app/pages/changeset-history/changeset-history.component.ts`
- 功能：项目下拉、日期范围、查询按钮、提交者筛选、结果表格

## Task 8: 实现合并候选页面

- `src/app/pages/merge-candidates/merge-candidates.component.ts`
- 功能：源/目标项目下拉、查询按钮、结果表格

## Task 9: 配置代理和启动脚本

- `proxy.conf.json`: `/api` -> `http://localhost:9000`
- 新增 `start-angular.ps1` 启动脚本
- 更新 `docker-compose.yml` 添加 angular-frontend 服务（可选，使用 nginx 托管静态文件）

## Task 10: 验证和测试

- 启动 Angular dev server (端口5001)
- 验证所有4个页面的功能与现有 Blazor Web 一致
- 确认 API 调用正常
