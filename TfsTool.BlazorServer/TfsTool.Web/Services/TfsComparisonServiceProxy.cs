using System.ComponentModel;
using TfsTool.Core.Models;
using TfsTool.Core.Services;

namespace TfsTool.Web.Services
{
    public class TfsComparisonServiceProxy : ITfsComparisonService
    {
        private readonly ITfsApiClient _apiClient;
        private readonly IConfiguration _configuration;

        public TfsComparisonServiceProxy(ITfsApiClient apiClient, IConfiguration configuration)
        {
            _apiClient = apiClient;
            _configuration = configuration;
        }

        public async Task<CompareResult> CompareChangesetsAsync(
            string sourceProjectPath,
            string sourceProjectName,
            string targetProjectPath,
            string targetProjectName,
            DateTime? startDate = null,
            DateTime? endDate = null,
            IProgress<string>? progress = null)
        {
            progress?.Report("正在调用 API 服务...");

            var request = new CompareRequest
            {
                TfsUrl = _configuration["TfsUrl"] ?? "",
                SourceProjectPath = sourceProjectPath,
                SourceProjectName = sourceProjectName,
                TargetProjectPath = targetProjectPath,
                TargetProjectName = targetProjectName,
                StartDate = startDate,
                EndDate = endDate
            };

            // 调用后端接口，后端已完成比较+状态合并逻辑
            var result = await _apiClient.CompareChangesetsWithStatusAsync(request);
            
            progress?.Report($"比较完成！已合并: {result.Merged.Count}, 未合并: {result.Unmerged.Count}");
            
            return result;
        }

        public async Task<List<ProjectInfo>> LoadProjectsFromConfig(string projectsConfig)
        {
            // 同步调用 API
            var tfsUrl = _configuration["TfsUrl"] ?? "";
            var result = await _apiClient.GetProjectsAsync(projectsConfig, tfsUrl);
            return result;
        }

        public async Task<List<ChangesetInfo>> GetChangesetHistoryAsync(
            string sourcePath,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var request = new ChangesetHistoryRequest
            {
                TfsUrl = _configuration["TfsUrl"] ?? "",
                SourcePath = sourcePath,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _apiClient.GetChangesetHistoryAsync(request);
            return result;
        }
    }
}
