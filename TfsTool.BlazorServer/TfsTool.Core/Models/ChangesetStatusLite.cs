namespace TfsTool.Core.Models
{
    /// <summary>
    /// 变更集状态轻量级信息（用于快速查询）
    /// </summary>
    public class ChangesetStatusLite
    {
        /// <summary>
        /// 变更集ID
        /// </summary>
        public string ChangesetId { get; set; } = string.Empty;

        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// 合并状态
        /// </summary>
        public ChangesetMergeStatus Status { get; set; }

        /// <summary>
        /// 状态名称
        /// </summary>
        public string StatusName => Status switch
        {
            ChangesetMergeStatus.Pending => "待处理",
            ChangesetMergeStatus.NeedMerge => "需要合并",
            ChangesetMergeStatus.NoNeedMerge => "不需要合并",
            ChangesetMergeStatus.LaterMerge => "稍后需要合并",
            ChangesetMergeStatus.ManuallyMerged => "已手动合并",
            _ => "未知"
        };
    }
}
