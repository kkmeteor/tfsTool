using Microsoft.AspNetCore.Mvc;
using TfsTool.ApiService.Services;

namespace TfsTool.ApiService.Controllers
{
    /// <summary>
    /// 变更集历史查询代理控制器，转发到 TfsService
    /// </summary>
    [ApiController]
    [Route("api/changesethistory")]
    public class ChangesetHistoryProxyController : ControllerBase
    {
        private readonly TfsApiProxyService _proxyService;
        private readonly ILogger<ChangesetHistoryProxyController> _logger;

        public ChangesetHistoryProxyController(
            TfsApiProxyService proxyService,
            ILogger<ChangesetHistoryProxyController> logger)
        {
            _proxyService = proxyService;
            _logger = logger;
        }

        /// <summary>
        /// 代理查询变更集历史
        /// </summary>
        [HttpPost("query")]
        public async Task<IActionResult> QueryChangesets([FromBody] ChangesetHistoryRequest request)
        {
            try
            {
                var result = await _proxyService.PostAsync("api/changesethistory/query", request);
                return Content(result!, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "代理 changesethistory query 请求失败");
                return StatusCode(500, new { Error = ex.Message });
            }
        }
    }

    /// <summary>
    /// 变更集历史查询请求
    /// </summary>
    public class ChangesetHistoryRequest
    {
        public string? TfsUrl { get; set; }
        public string? SourcePath { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
