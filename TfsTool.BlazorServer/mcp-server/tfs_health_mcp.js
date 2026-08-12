import { FastMCP } from "fastmcp";
import { z } from "zod";

// 初始化FastMCP服务器
const server = new FastMCP({
  name: "TFS Tools",
  version: "1.0.0",
});

// 目标URL（支持通过环境变量 API_BASE_URL 覆盖）
const API_BASE_URL = process.env.API_BASE_URL || "http://10.10.11.194:9000";
const HEALTH_CHECK_URL = `${API_BASE_URL}/api/tfs/health`;
const CHANGESET_HISTORY_URL = `${API_BASE_URL}/api/changesethistory/query`;
const COMPARE_WITH_STATUS_URL = `${API_BASE_URL}/api/tfs/comparewithstatus`;

// 超时配置（毫秒）
const DEFAULT_TIMEOUT = 60000;          // 普通请求 1 分钟
const COMPARE_WITH_STATUS_TIMEOUT = 600000; // comparewithstatus 请求 10 分钟（TFS查询耗时较长）

/**
 * 带超时的 fetch 封装
 * @param {string} url - 请求URL
 * @param {object} options - fetch 选项
 * @param {number} timeout - 超时时间（毫秒）
 * @returns {Promise<Response>}
 */
function fetchWithTimeout(url, options, timeout) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeout);
  return fetch(url, { ...options, signal: controller.signal }).finally(() => clearTimeout(timer));
}

// SourcePath 代号映射表
const SOURCE_PATH_ALIAS = {
  // 项目名称代号
  "flight": "$/PET-CT Software Project/PET-CT flight",
  "flight plus": "$/PET-CT Software Project/PET-CT flight plus",
  "flightplus": "$/PET-CT Software Project/PET-CT flight plus",
  "flight-plus": "$/PET-CT Software Project/PET-CT flight plus",
  "nova": "$/PET-CT Software Project/S2 main",
  
  // 带"产品"后缀的名称
  "flight产品": "$/PET-CT Software Project/PET-CT flight",
  "flight plus产品": "$/PET-CT Software Project/PET-CT flight plus",
  "flightplus产品": "$/PET-CT Software Project/PET-CT flight plus",
  "flight-plus产品": "$/PET-CT Software Project/PET-CT flight plus",
  "nova产品": "$/PET-CT Software Project/S2 main",
  "s2产品": "$/PET-CT Software Project/S2 main",
  
  // 分支/版本名称映射
  // Flight 相关版本
  "2.0": "$/PET-CT Software Project/PET-CT flight",
  "2.0.x": "$/PET-CT Software Project/PET-CT flight",
  "v2.0": "$/PET-CT Software Project/PET-CT flight",
  "main": "$/PET-CT Software Project/PET-CT flight",
  "master": "$/PET-CT Software Project/PET-CT flight",
  "develop": "$/PET-CT Software Project/PET-CT flight",
  "dev": "$/PET-CT Software Project/PET-CT flight",
  
  // Flight Plus 相关版本
  "flight plus 2.0": "$/PET-CT Software Project/PET-CT flight plus",
  "flight plus 2.0.x": "$/PET-CT Software Project/PET-CT flight plus",
  "flight plus main": "$/PET-CT Software Project/PET-CT flight plus",
  "flight plus master": "$/PET-CT Software Project/PET-CT flight plus",
  
  // Nova 相关版本
  "nova main": "$/PET-CT Software Project/S2 main",
  "nova master": "$/PET-CT Software Project/S2 main",
  "s2 main": "$/PET-CT Software Project/S2 main",
  "s2": "$/PET-CT Software Project/S2 main",
};

/**
 * 解析sourcePath参数，支持代号和完整路径
 * @param {string} sourcePath - 用户输入的sourcePath(可以是代号或完整路径)
 * @returns {string} - 解析后的完整sourcePath
 */
function resolveSourcePath(sourcePath) {
  if (!sourcePath) {
    // 默认返回nova
    return SOURCE_PATH_ALIAS["nova"];
  }
  
  // 转换为小写进行匹配
  let lowerPath = sourcePath.toLowerCase().trim();
  
  // 移除常见的后缀词汇
  lowerPath = lowerPath.replace(/(产品|project|版本|version)$/i, '').trim();
  
  // 检查是否是代号
  if (SOURCE_PATH_ALIAS[lowerPath]) {
    return SOURCE_PATH_ALIAS[lowerPath];
  }
  
  // 如果不是代号，则认为是完整路径，直接返回
  return sourcePath;
}

// 工具1：检查TFS服务健康状态
server.addTool({
  name: "check_tfs_health",
  description: "检查TFS服务的健康状态，返回JSON格式的健康信息",
  parameters: z.object({}),
  execute: async () => {
    try {
      const response = await fetch(HEALTH_CHECK_URL, {
        method: "GET",
        headers: {
          "Content-Type": "application/json",
        },
      });

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      const healthData = await response.json();

      // 返回JSON格式的结果
      return JSON.stringify(
        {
          Status: healthData.Status || "Unknown",
          Time: healthData.Time || "Unknown",
        },
        null,
        2
      );
    } catch (error) {
      const errorMessage = error.message || "未知错误";
      
      if (errorMessage.includes("ECONNREFUSED") || errorMessage.includes("ENOTFOUND")) {
        console.error("无法连接到TFS服务");
        return JSON.stringify({
          Status: "Unreachable",
          Time: "N/A",
          Error: "无法连接到服务",
        }, null, 2);
      } else if (errorMessage.includes("ETIMEDOUT") || errorMessage.includes("timeout")) {
        console.error("连接TFS服务超时");
        return JSON.stringify({
          Status: "Timeout",
          Time: "N/A",
          Error: "连接超时",
        }, null, 2);
      } else {
        console.error(`检查健康状态时出错: ${errorMessage}`);
        return JSON.stringify({
          Status: "Error",
          Time: "N/A",
          Error: errorMessage,
        }, null, 2);
      }
    }
  },
});

// 工具2：查询TFS变更集历史
server.addTool({
  name: "query_changeset_history",
  description: "查询TFS变更集历史记录，可以根据日期范围和提交人筛选结果",
  parameters: z.object({
    startDate: z.string().describe("开始日期，格式：YYYY-MM-DD，例如：2026-01-01"),
    endDate: z.string().describe("结束日期，格式：YYYY-MM-DD，例如：2026-05-31"),
    submitter: z.string().optional().describe("可选，提交人姓名，用于筛选特定用户的提交记录"),
    tfsUrl: z.string().optional().describe("可选，TFS服务器URL，默认：http://10.10.10.63:8080/tfs/DefaultCollection"),
    sourcePath: z.string().optional().describe("可选，源码路径、项目代号、分支或版本名称。\n项目代号：flight、flight plus、nova\n版本/分支：2.0、v2.0、main、master、develop、nova main等\n默认：nova\n"),
  }),
  execute: async (args) => {
    try {
      // 构建请求体
      const requestBody = {
        TfsUrl: args.tfsUrl || "http://10.10.10.63:8080/tfs/DefaultCollection",
        SourcePath: resolveSourcePath(args.sourcePath),
        StartDate: args.startDate,
        EndDate: args.endDate,
      };

      console.error(`查询变更集历史: ${JSON.stringify(requestBody)}`);
      console.error(`使用的sourcePath: ${requestBody.SourcePath} (原始输入: ${args.sourcePath || "未指定，使用默认值"})`);

      // 发送POST请求
      const response = await fetch(CHANGESET_HISTORY_URL, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify(requestBody),
      });

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      let changesets = await response.json();

      // 如果指定了提交人，进行筛选
      if (args.submitter) {
        changesets = changesets.filter(
          (item) => item.Submitter.toLowerCase() === args.submitter.toLowerCase()
        );
        console.error(`筛选提交人 "${args.submitter}" 的记录，共 ${changesets.length} 条`);
      }

      // 返回结果
      if (changesets.length === 0) {
        return JSON.stringify({
          message: "未找到符合条件的变更集记录",
          count: 0,
          data: [],
        }, null, 2);
      }

      return JSON.stringify({
        message: `找到 ${changesets.length} 条变更集记录`,
        count: changesets.length,
        data: changesets,
      }, null, 2);
    } catch (error) {
      const errorMessage = error.message || "未知错误";
      
      if (errorMessage.includes("ECONNREFUSED") || errorMessage.includes("ENOTFOUND")) {
        console.error("无法连接到TFS服务");
        return JSON.stringify({
          Status: "Unreachable",
          Error: "无法连接到服务",
        }, null, 2);
      } else if (errorMessage.includes("ETIMEDOUT") || errorMessage.includes("timeout")) {
        console.error("连接TFS服务超时");
        return JSON.stringify({
          Status: "Timeout",
          Error: "连接超时",
        }, null, 2);
      } else {
        console.error(`查询变更集历史时出错: ${errorMessage}`);
        return JSON.stringify({
          Status: "Error",
          Error: errorMessage,
        }, null, 2);
      }
    }
  },
});

// 工具3：比较变更集状态并筛选待处理/需要合并项
server.addTool({
  name: "compare_with_status",
  description: "比较源项目和目标项目之间的变更集，并合并本地状态标记。\n" +
    "自动筛选出【待处理(Pending)】和【需要合并(NeedMerge)】的变更集展示给用户。\n" +
    "注意：此接口调用耗时较长（通常2-5分钟），请耐心等待。建议始终指定日期范围以加速查询。",
  timeoutMs: 600000, // 10分钟超时，TFS比较操作涉及多次QueryHistory查询，耗时较长
  parameters: z.object({
    tfsUrl: z.string().optional().describe("可选，TFS服务器URL，默认：http://10.10.10.63:8080/tfs/DefaultCollection"),
    sourceProjectPath: z.string().describe("源项目路径，如：$/PET-CT Software Project/S2 main"),
    sourceProjectName: z.string().describe("源项目名称，如：nova"),
    targetProjectPath: z.string().describe("目标项目路径，如：$/PET-CT Software Project/PET-CT flight"),
    targetProjectName: z.string().describe("目标项目名称，如：flight"),
    startDate: z.string().describe("开始日期，格式：YYYY-MM-DD。强烈建议指定以缩短查询时间"),
    endDate: z.string().describe("结束日期，格式：YYYY-MM-DD。强烈建议指定以缩短查询时间"),
  }),
  execute: async (args) => {
    try {
      // 如果未提供日期范围，默认查询最近1个月
      const now = new Date();
      const oneMonthAgo = new Date(now);
      oneMonthAgo.setMonth(oneMonthAgo.getMonth() - 1);
      const formatDate = (d) => d.toISOString().split("T")[0];

      const startDate = args.startDate || formatDate(oneMonthAgo);
      const endDate = args.endDate || formatDate(now);

      const requestBody = {
        TfsUrl: args.tfsUrl || "http://10.10.10.63:8080/tfs/DefaultCollection",
        SourceProjectPath: args.sourceProjectPath,
        SourceProjectName: args.sourceProjectName,
        TargetProjectPath: args.targetProjectPath,
        TargetProjectName: args.targetProjectName,
        StartDate: startDate,
        EndDate: endDate,
      };

      console.error(`[compare_with_status] 请求参数: ${JSON.stringify(requestBody)}`);
      console.error(`[compare_with_status] 日期范围: ${startDate} ~ ${endDate}，预计需要2-5分钟...`);

      const response = await fetchWithTimeout(COMPARE_WITH_STATUS_URL, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(requestBody),
      }, COMPARE_WITH_STATUS_TIMEOUT);

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      const result = await response.json();

      // API返回结构: { Merged: [...], Unmerged: [...] }
      // 只保留 Unmerged 分组的数据（未合并的变更集）
      const unmergedItems = result.Unmerged || [];
      const mergedCount = (result.Merged || []).length;

      // MergeStatus 枚举值：Pending=0, NeedMerge=1, NoNeedMerge=2, LaterMerge=3, ManuallyMerged=4
      const TARGET_STATUSES = [0, 1];
      const STATUS_NAMES = { 0: "待处理", 1: "需要合并" };

      // 从 Unmerged 列表中筛选待处理/需要合并的状态
      const filtered = unmergedItems.filter(
        (item) => TARGET_STATUSES.includes(item.MergeStatus)
      );

      // 为结果添加可读的状态名称
      const enriched = filtered.map((item) => ({
        Id: item.Id,
        Submitter: item.Submitter,
        Date: item.Date,
        Description: item.Description,
        Reviewer: item.Reviewer,
        StoryOrBugId: item.StoryOrBugId,
        MergeStatus: item.MergeStatus,
        MergeStatusName: STATUS_NAMES[item.MergeStatus] || "未知",
      }));

      console.error(`[compare_with_status] Unmerged: ${unmergedItems.length} 条, Merged: ${mergedCount} 条, 筛选出待处理/需要合并: ${enriched.length} 条`);

      if (enriched.length === 0) {
        return JSON.stringify({
          message: "没有找到待处理或需要合并的变更集",
          mergedCount: mergedCount,
          unmergedCount: unmergedItems.length,
          filteredCount: 0,
          data: [],
        }, null, 2);
      }

      return JSON.stringify({
        message: `找到 ${enriched.length} 条待处理/需要合并的变更集（Unmerged ${unmergedItems.length} 条, Merged ${mergedCount} 条）`,
        mergedCount: mergedCount,
        unmergedCount: unmergedItems.length,
        filteredCount: enriched.length,
        data: enriched,
      }, null, 2);
    } catch (error) {
      const errorMessage = error.message || "未知错误";

      if (errorMessage.includes("abort")) {
        console.error("[compare_with_status] 请求超时（超过10分钟）");
        return JSON.stringify({
          Status: "Timeout",
          Error: "请求超时，比较操作涉及3次TFS QueryHistory查询，耗时较长（超过10分钟）。建议：缩小日期范围后重试",
        }, null, 2);
      } else if (errorMessage.includes("ECONNREFUSED") || errorMessage.includes("ENOTFOUND")) {
        console.error("[compare_with_status] 无法连接到TFS服务");
        return JSON.stringify({
          Status: "Unreachable",
          Error: "无法连接到服务，请确认TFS代理服务已启动（start-api-only.ps1）",
        }, null, 2);
      } else {
        console.error(`[compare_with_status] 出错: ${errorMessage}`);
        return JSON.stringify({
          Status: "Error",
          Error: errorMessage,
        }, null, 2);
      }
    }
  },
});

// 启动服务器
// 通过环境变量 MCP_TRANSPORT 切换模式：
//   - "stdio"（默认）：本地 stdio 模式，供本机 MCP 客户端使用
//   - "httpStream"：HTTP 服务模式，同时提供 /mcp（Streamable HTTP）和 /sse（SSE）端点
const TRANSPORT = process.env.MCP_TRANSPORT || "stdio";

if (TRANSPORT === "httpStream") {
  const PORT = parseInt(process.env.MCP_PORT || "8808");
  console.error(`[TFS MCP] 启动 HTTP 服务模式，监听端口 ${PORT}...`);
  console.error(`[TFS MCP] Streamable HTTP: http://0.0.0.0:${PORT}/mcp`);
  console.error(`[TFS MCP] SSE 兼容端点:   http://0.0.0.0:${PORT}/sse`);
  server.start({
    transportType: "httpStream",
    httpStream: {
      port: PORT,
      host: "0.0.0.0",
    },
  });
} else {
  server.start({
    transportType: "stdio",
  });
}
