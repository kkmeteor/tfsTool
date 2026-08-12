using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TfsTool.ApiService.Models;
using TfsTool.ApiService.Services;

namespace TfsTool.ApiService.Controllers
{
    /// <summary>
    /// TFS 操作代理控制器，将 TFS 相关请求转发到 TfsService，
    /// 并在需要时合并本地 ChangesetStatus 数据
    /// </summary>
    [ApiController]
    [Route("api/tfs")]
    public class TfsProxyController : ControllerBase
    {
        private readonly TfsApiProxyService _proxyService;
        private readonly ChangesetStatusService _statusService;
        private readonly ILogger<TfsProxyController> _logger;

        public TfsProxyController(
            TfsApiProxyService proxyService,
            ChangesetStatusService statusService,
            ILogger<TfsProxyController> logger)
        {
            _proxyService = proxyService;
            _statusService = statusService;
            _logger = logger;
        }

        /// <summary>
        /// 代理 TFS 变更集比较（纯 TFS 数据，不含本地状态）
        /// </summary>
        [HttpPost("compare")]
        public async Task<IActionResult> CompareChangesets([FromBody] CompareRequest request)
        {
            try
            {
                var result = await _proxyService.PostAsync("api/tfs/compare", request);
                return Content(result!, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "代理 compare 请求失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 比较变更集并合并本地状态（核心功能：TFS 比较 + 本地状态合并）
        /// </summary>
        [HttpPost("comparewithstatus")]
        public async Task<IActionResult> CompareChangesetsWithStatus([FromBody] CompareRequest request)
        {
            try
            {
                // 1. 调用 TfsService 执行 TFS 比较
                var tfsResultJson = await _proxyService.PostAsync("api/tfs/compare", request);
                var tfsResult = JObject.Parse(tfsResultJson!);

                // 2. 加载本地状态
                var statusEntities = _statusService.GetAllChangesets(
                    request.SourceProjectPath ?? "", request.TargetProjectPath ?? "");
                var statusDict = statusEntities.ToDictionary(
                    s => $"{s.ChangesetId}_{request.SourceProjectPath}_{request.TargetProjectPath}",
                    s => s.Status);

                // 3. 合并本地状态到 TFS 比较结果中
                MergeStatusIntoChangesets(tfsResult["Merged"] as JArray, statusDict,
                    request.SourceProjectPath, request.TargetProjectPath);
                MergeStatusIntoChangesets(tfsResult["Unmerged"] as JArray, statusDict,
                    request.SourceProjectPath, request.TargetProjectPath);

                return Content(tfsResult.ToString(Formatting.None), "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "代理 comparewithstatus 请求失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 代理获取合并候选项
        /// </summary>
        [HttpPost("mergecandidates")]
        public async Task<IActionResult> GetMergeCandidates([FromBody] MergeCandidatesRequest request)
        {
            try
            {
                var result = await _proxyService.PostAsync("api/tfs/mergecandidates", request);
                return Content(result!, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "代理 mergecandidates 请求失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 代理获取项目列表
        /// </summary>
        [HttpGet("projects")]
        public async Task<IActionResult> GetProjects([FromQuery] string config, [FromQuery] string tfsUrl)
        {
            try
            {
                var result = await _proxyService.GetAsync($"api/tfs/projects?config={Uri.EscapeDataString(config ?? "")}&tfsUrl={Uri.EscapeDataString(tfsUrl ?? "")}");
                return Content(result!, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "代理 projects 请求失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 健康检查（本地 + TfsService）
        /// </summary>
        [HttpGet("health")]
        public async Task<IActionResult> Health()
        {
            var healthInfo = new Dictionary<string, object>
            {
                ["Status"] = "Healthy",
                ["Time"] = DateTime.Now,
                ["Service"] = "ApiService"
            };

            // 检查 TfsService 连通性
            try
            {
                var tfsHealth = await _proxyService.GetAsync("api/tfs/health");
                healthInfo["TfsService"] = "Connected";
                healthInfo["TfsServiceDetail"] = tfsHealth;
            }
            catch (Exception ex)
            {
                healthInfo["TfsService"] = "Disconnected";
                healthInfo["TfsServiceError"] = ex.Message;
            }

            return Ok(healthInfo);
        }

        /// <summary>
        /// 将本地状态合并到 TFS 比较结果的变更集列表中
        /// </summary>
        private void MergeStatusIntoChangesets(
            JArray? changesets,
            Dictionary<string, TfsTool.Core.Models.ChangesetMergeStatus> statusDict,
            string sourceProjectPath,
            string targetProjectPath)
        {
            if (changesets == null) return;

            foreach (var item in changesets)
            {
                var csId = item["Id"]?.ToString();
                if (csId == null) continue;

                var key = $"{csId}_{sourceProjectPath}_{targetProjectPath}";
                if (statusDict.TryGetValue(key, out var status))
                {
                    item["MergeStatus"] = (int)status;
                }
            }
        }
    }

    /// <summary>
    /// 合并候选项请求
    /// </summary>
    public class MergeCandidatesRequest
    {
        public string? TfsUrl { get; set; }
        public string? SourcePath { get; set; }
        public string? TargetPath { get; set; }
    }
}
