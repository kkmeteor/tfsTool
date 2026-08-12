using System.Net.Http.Json;
using System.Text.Json;
using TfsTool.Core.Models;
using TfsTool.Core.Services;

namespace TfsTool.Web.Services
{
    /// <summary>
    /// 变更集状态服务代理（通过 HTTP API 调用后端服务）
    /// </summary>
    public class ChangesetStatusServiceProxy : IChangesetStatusService
    {
        private readonly HttpClient _httpClient;

        public ChangesetStatusServiceProxy(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("TfsApiService");
        }

        /// <summary>
        /// 获取变更集状态
        /// </summary>
        public async Task<ChangesetStatusInfo?> GetStatusAsync(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"api/changesetstatus/get?changesetId={Uri.EscapeDataString(changesetId)}" +
                    $"&sourceProjectPath={Uri.EscapeDataString(sourceProjectPath)}" +
                    $"&targetProjectPath={Uri.EscapeDataString(targetProjectPath)}");

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<ChangesetStatusInfo>>();
                return result?.Data;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取变更集状态失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 更新变更集状态
        /// </summary>
        public async Task<bool> UpdateStatusAsync(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus newStatus,
            string? operatorName = null,
            string? remark = null)
        {
            try
            {
                var request = new UpdateStatusRequest
                {
                    ChangesetId = changesetId,
                    SourceProjectPath = sourceProjectPath,
                    TargetProjectPath = targetProjectPath,
                    NewStatus = newStatus,
                    Operator = operatorName,
                    Remark = remark
                };

                var response = await _httpClient.PostAsJsonAsync("api/changesetstatus/update", request);
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<bool>>();
                return result?.Success ?? false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新变更集状态失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 批量更新变更集状态
        /// </summary>
        public async Task<int> BatchUpdateStatusAsync(
            List<string> changesetIds,
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus newStatus,
            string? operatorName = null,
            string? remark = null)
        {
            try
            {
                var request = new BatchUpdateStatusRequest
                {
                    ChangesetIds = changesetIds,
                    SourceProjectPath = sourceProjectPath,
                    TargetProjectPath = targetProjectPath,
                    NewStatus = newStatus,
                    Operator = operatorName,
                    Remark = remark
                };

                var response = await _httpClient.PostAsJsonAsync("api/changesetstatus/batchupdate", request);
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<int>>();
                return result?.Data ?? 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"批量更新变更集状态失败: {ex.Message}");
                return 0;
            }
        }

        /// <summary>
        /// 获取指定项目和状态的变更集列表
        /// </summary>
        public async Task<List<ChangesetStatusInfo>> GetChangesetsByStatusAsync(
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus status)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"api/changesetstatus/list?sourceProjectPath={Uri.EscapeDataString(sourceProjectPath)}" +
                    $"&targetProjectPath={Uri.EscapeDataString(targetProjectPath)}" +
                    $"&status={(int)status}");

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ChangesetStatusInfo>>>();
                return result?.Data ?? new List<ChangesetStatusInfo>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取变更集列表失败: {ex.Message}");
                return new List<ChangesetStatusInfo>();
            }
        }

        /// <summary>
        /// 获取指定项目的所有变更集状态
        /// </summary>
        public async Task<List<ChangesetStatusInfo>> GetAllChangesetsAsync(
            string sourceProjectPath,
            string targetProjectPath)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"api/changesetstatus/all?sourceProjectPath={Uri.EscapeDataString(sourceProjectPath)}" +
                    $"&targetProjectPath={Uri.EscapeDataString(targetProjectPath)}");

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ChangesetStatusInfo>>>();
                return result?.Data ?? new List<ChangesetStatusInfo>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取所有变更集状态失败: {ex.Message}");
                return new List<ChangesetStatusInfo>();
            }
        }

        /// <summary>
        /// 获取统计信息
        /// </summary>
        public async Task<Dictionary<ChangesetMergeStatus, int>> GetStatisticsAsync(
            string sourceProjectPath,
            string targetProjectPath)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"api/changesetstatus/statistics?sourceProjectPath={Uri.EscapeDataString(sourceProjectPath)}" +
                    $"&targetProjectPath={Uri.EscapeDataString(targetProjectPath)}");

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<Dictionary<int, int>>>();
                
                if (result?.Data == null)
                    return new Dictionary<ChangesetMergeStatus, int>();

                // 将 int 键转换为枚举
                return result.Data.ToDictionary(
                    kvp => (ChangesetMergeStatus)kvp.Key,
                    kvp => kvp.Value
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取统计信息失败: {ex.Message}");
                return new Dictionary<ChangesetMergeStatus, int>();
            }
        }

        /// <summary>
        /// 获取指定项目的所有变更集状态（轻量级，仅包含ID和状态）
        /// </summary>
        public async Task<List<ChangesetStatusLite>> GetAllChangesetsLiteAsync(
            string sourceProjectPath,
            string targetProjectPath)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"api/changesetstatus/alllite?sourceProjectPath={Uri.EscapeDataString(sourceProjectPath)}" +
                    $"&targetProjectPath={Uri.EscapeDataString(targetProjectPath)}");

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ChangesetStatusLite>>>();
                return result?.Data ?? new List<ChangesetStatusLite>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取轻量级变更集状态失败: {ex.Message}");
                return new List<ChangesetStatusLite>();
            }
        }
    }

    #region API 响应模型

    public class ApiResponse<T>
    {
        public T? Data { get; set; }
        public bool Success { get; set; }
        public string? Message { get; set; }
    }

    public class UpdateStatusRequest
    {
        public string ChangesetId { get; set; } = string.Empty;
        public string SourceProjectPath { get; set; } = string.Empty;
        public string TargetProjectPath { get; set; } = string.Empty;
        public ChangesetMergeStatus NewStatus { get; set; }
        public string? Operator { get; set; }
        public string? Remark { get; set; }
    }

    public class BatchUpdateStatusRequest
    {
        public List<string> ChangesetIds { get; set; } = new();
        public string SourceProjectPath { get; set; } = string.Empty;
        public string TargetProjectPath { get; set; } = string.Empty;
        public ChangesetMergeStatus NewStatus { get; set; }
        public string? Operator { get; set; }
        public string? Remark { get; set; }
    }

    #endregion
}
