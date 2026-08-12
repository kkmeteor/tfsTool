using System.Collections.Generic;
using System.Threading.Tasks;
using TfsTool.Core.Models;

namespace TfsTool.Core.Services
{
    /// <summary>
    /// 变更集状态服务接口
    /// </summary>
    public interface IChangesetStatusService
    {
        /// <summary>
        /// 获取变更集状态
        /// </summary>
        Task<ChangesetStatusInfo?> GetStatusAsync(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath);

        /// <summary>
        /// 更新变更集状态
        /// </summary>
        Task<bool> UpdateStatusAsync(
            string changesetId,
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus newStatus,
            string? operatorName = null,
            string? remark = null);

        /// <summary>
        /// 批量更新变更集状态
        /// </summary>
        Task<int> BatchUpdateStatusAsync(
            List<string> changesetIds,
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus newStatus,
            string? operatorName = null,
            string? remark = null);

        /// <summary>
        /// 获取指定项目和状态的变更集列表
        /// </summary>
        Task<List<ChangesetStatusInfo>> GetChangesetsByStatusAsync(
            string sourceProjectPath,
            string targetProjectPath,
            ChangesetMergeStatus status);

        /// <summary>
        /// 获取指定项目的所有变更集状态
        /// </summary>
        Task<List<ChangesetStatusInfo>> GetAllChangesetsAsync(
            string sourceProjectPath,
            string targetProjectPath);

        /// <summary>
        /// 获取统计信息
        /// </summary>
        Task<Dictionary<ChangesetMergeStatus, int>> GetStatisticsAsync(
            string sourceProjectPath,
            string targetProjectPath);

        /// <summary>
        /// 获取指定项目的所有变更集状态（轻量级，仅包含ID和状态）
        /// </summary>
        Task<List<ChangesetStatusLite>> GetAllChangesetsLiteAsync(
            string sourceProjectPath,
            string targetProjectPath);
    }
}
