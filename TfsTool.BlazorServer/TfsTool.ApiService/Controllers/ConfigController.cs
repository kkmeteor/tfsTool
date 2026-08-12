using Microsoft.AspNetCore.Mvc;
using TfsTool.Core.Models;

namespace TfsTool.ApiService.Controllers
{
    /// <summary>
    /// 配置信息控制器，提供项目列表等配置查询
    /// </summary>
    [ApiController]
    [Route("api/config")]
    public class ConfigController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<ConfigController> _logger;

        public ConfigController(
            IConfiguration configuration,
            ILogger<ConfigController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// 获取可用项目列表（从 AvailableProjects 配置解析）
        /// </summary>
        [HttpGet("projects")]
        public IActionResult GetProjects()
        {
            try
            {
                var config = _configuration["AvailableProjects"] ?? "";
                var projects = ParseProjects(config);

                return Ok(new
                {
                    Success = true,
                    Data = projects,
                    Message = $"成功获取 {projects.Count} 个项目配置"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取项目配置失败");
                return StatusCode(500, new { Success = false, Error = ex.Message });
            }
        }

        /// <summary>
        /// 解析 AvailableProjects 配置字符串为 ProjectInfo 列表
        /// 格式: DisplayName|Path;DisplayName|Path;...
        /// </summary>
        private static List<ProjectInfo> ParseProjects(string config)
        {
            var projects = new List<ProjectInfo>();

            if (string.IsNullOrWhiteSpace(config))
            {
                return projects;
            }

            var entries = config.Split(';', StringSplitOptions.RemoveEmptyEntries);
            foreach (var entry in entries)
            {
                var parts = entry.Split('|', 2);
                if (parts.Length == 2)
                {
                    projects.Add(new ProjectInfo
                    {
                        DisplayName = parts[0].Trim(),
                        Path = parts[1].Trim()
                    });
                }
            }

            return projects;
        }
    }
}
