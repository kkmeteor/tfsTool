using Microsoft.AspNetCore.Mvc;
using TfsTool.ApiService.Models;
using TfsTool.ApiService.Services;
using TfsTool.Core.Models;

namespace TfsTool.ApiService.Controllers
{
    /// <summary>
    /// 变更集状态管理 API 控制器
    /// </summary>
    [ApiController]
    [Route("api/changesetstatus")]
    public class ChangesetStatusController : ControllerBase
    {
        private readonly ChangesetStatusService _statusService;
        private readonly ILogger<ChangesetStatusController> _logger;

        public ChangesetStatusController(
            ChangesetStatusService statusService,
            ILogger<ChangesetStatusController> logger)
        {
            _statusService = statusService;
            _logger = logger;
        }

        /// <summary>
        /// 获取变更集状态
        /// </summary>
        [HttpGet("get")]
        public IActionResult GetStatus(
            [FromQuery] string changesetId,
            [FromQuery] string sourceProjectPath,
            [FromQuery] string targetProjectPath)
        {
            try
            {
                if (string.IsNullOrEmpty(changesetId) ||
                    string.IsNullOrEmpty(sourceProjectPath) ||
                    string.IsNullOrEmpty(targetProjectPath))
                {
                    return BadRequest("参数不能为空");
                }

                var status = _statusService.GetStatus(changesetId, sourceProjectPath, targetProjectPath);

                if (status == null)
                {
                    return Ok(new
                    {
                        Exists = false,
                        Status = ChangesetMergeStatus.Pending,
                        Message = "状态记录不存在，返回默认状态"
                    });
                }

                return Ok(new
                {
                    Exists = true,
                    Status = status.Status,
                    StatusName = GetStatusName(status.Status),
                    StatusEntity = status
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取状态失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 更新变更集状态
        /// </summary>
        [HttpPost("update")]
        public IActionResult UpdateStatus([FromBody] UpdateStatusRequest request)
        {
            try
            {
                if (request == null ||
                    string.IsNullOrEmpty(request.ChangesetId) ||
                    string.IsNullOrEmpty(request.SourceProjectPath) ||
                    string.IsNullOrEmpty(request.TargetProjectPath))
                {
                    return BadRequest("参数不能为空");
                }

                var success = _statusService.UpdateStatus(
                    request.ChangesetId,
                    request.SourceProjectPath,
                    request.TargetProjectPath,
                    request.NewStatus,
                    request.Operator,
                    request.Remark
                );

                return Ok(new
                {
                    Success = success,
                    Message = $"变更集 {request.ChangesetId} 状态已更新为: {GetStatusName(request.NewStatus)}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "更新状态失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 批量更新变更集状态
        /// </summary>
        [HttpPost("batchupdate")]
        public IActionResult BatchUpdateStatus([FromBody] BatchUpdateStatusRequest request)
        {
            try
            {
                if (request == null ||
                    request.ChangesetIds == null ||
                    request.ChangesetIds.Count == 0 ||
                    string.IsNullOrEmpty(request.SourceProjectPath) ||
                    string.IsNullOrEmpty(request.TargetProjectPath))
                {
                    return BadRequest("参数不能为空");
                }

                var updatedCount = _statusService.BatchUpdateStatus(
                    request.ChangesetIds,
                    request.SourceProjectPath,
                    request.TargetProjectPath,
                    request.NewStatus,
                    request.Operator,
                    request.Remark
                );

                return Ok(new
                {
                    Success = true,
                    Data = updatedCount,
                    Message = $"成功更新 {updatedCount} 个变更集状态为: {GetStatusName(request.NewStatus)}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "批量更新状态失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 获取指定项目和状态的变更集列表
        /// </summary>
        [HttpGet("list")]
        public IActionResult GetChangesetsByStatus(
            [FromQuery] string sourceProjectPath,
            [FromQuery] string targetProjectPath,
            [FromQuery] ChangesetMergeStatus status)
        {
            try
            {
                if (string.IsNullOrEmpty(sourceProjectPath) || string.IsNullOrEmpty(targetProjectPath))
                {
                    return BadRequest("项目路径不能为空");
                }

                var changesets = _statusService.GetChangesetsByStatus(
                    sourceProjectPath, targetProjectPath, status);

                return Ok(new
                {
                    Count = changesets.Count,
                    Status = status,
                    StatusName = GetStatusName(status),
                    Changesets = changesets
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取变更集列表失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 获取指定项目的所有变更集状态（轻量级）
        /// </summary>
        [HttpGet("alllite")]
        public IActionResult GetAllChangesetsLite(
            [FromQuery] string sourceProjectPath,
            [FromQuery] string targetProjectPath)
        {
            try
            {
                if (string.IsNullOrEmpty(sourceProjectPath) || string.IsNullOrEmpty(targetProjectPath))
                {
                    return BadRequest("项目路径不能为空");
                }

                var changesets = _statusService.GetAllChangesets(sourceProjectPath, targetProjectPath);
                var liteList = changesets.Select(x => new
                {
                    ChangesetId = x.ChangesetId,
                    Key = $"{x.ChangesetId}_{sourceProjectPath}_{targetProjectPath}",
                    Status = x.Status
                }).ToList();

                return Ok(new ApiResponse
                {
                    Success = true,
                    Data = liteList,
                    Message = $"成功获取 {liteList.Count} 条变更集状态"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取变更集状态列表失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 获取统计信息
        /// </summary>
        [HttpGet("statistics")]
        public IActionResult GetStatistics(
            [FromQuery] string sourceProjectPath,
            [FromQuery] string targetProjectPath)
        {
            try
            {
                if (string.IsNullOrEmpty(sourceProjectPath) || string.IsNullOrEmpty(targetProjectPath))
                {
                    return BadRequest("项目路径不能为空");
                }

                var stats = _statusService.GetStatistics(sourceProjectPath, targetProjectPath);

                var result = stats.ToDictionary(
                    s => s.Key,
                    s => new
                    {
                        StatusName = GetStatusName(s.Key),
                        Count = s.Value
                    }
                );

                return Ok(new
                {
                    Statistics = result,
                    Total = stats.Values.Sum()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取统计信息失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// 删除变更集状态记录
        /// </summary>
        [HttpDelete("delete/{id}")]
        public IActionResult DeleteStatus(int id)
        {
            try
            {
                var success = _statusService.DeleteStatus(id);

                if (success)
                {
                    return Ok(new { Success = true, Message = "删除成功" });
                }
                else
                {
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "删除状态失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        #region 辅助方法

        private string GetStatusName(ChangesetMergeStatus status)
        {
            return status switch
            {
                ChangesetMergeStatus.Pending => "待处理",
                ChangesetMergeStatus.NeedMerge => "需要合并",
                ChangesetMergeStatus.NoNeedMerge => "不需要合并",
                ChangesetMergeStatus.LaterMerge => "稍后需要合并",
                ChangesetMergeStatus.ManuallyMerged => "已手动合并",
                _ => "未知"
            };
        }

        #endregion
    }

    #region 请求/响应模型

    /// <summary>
    /// API 响应包装类
    /// </summary>
    public class ApiResponse
    {
        public bool Success { get; set; }
        public object? Data { get; set; }
        public string? Message { get; set; }
    }

    /// <summary>
    /// 更新状态请求
    /// </summary>
    public class UpdateStatusRequest
    {
        public string? ChangesetId { get; set; }
        public string? SourceProjectPath { get; set; }
        public string? TargetProjectPath { get; set; }
        public ChangesetMergeStatus NewStatus { get; set; }
        public string? Operator { get; set; }
        public string? Remark { get; set; }
    }

    /// <summary>
    /// 批量更新状态请求
    /// </summary>
    public class BatchUpdateStatusRequest
    {
        public List<string>? ChangesetIds { get; set; }
        public string? SourceProjectPath { get; set; }
        public string? TargetProjectPath { get; set; }
        public ChangesetMergeStatus NewStatus { get; set; }
        public string? Operator { get; set; }
        public string? Remark { get; set; }
    }

    #endregion
}
