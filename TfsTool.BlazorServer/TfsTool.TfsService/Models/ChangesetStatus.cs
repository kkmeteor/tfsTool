namespace TfsTool.TfsService.Models
{
    /// <summary>
    /// 变更集合并状态枚举
    /// </summary>
    public enum ChangesetMergeStatus
    {
        /// <summary>
        /// 待处理（默认状态）
        /// </summary>
        Pending = 0,

        /// <summary>
        /// 需要合并
        /// </summary>
        NeedMerge = 1,

        /// <summary>
        /// 不需要合并
        /// </summary>
        NoNeedMerge = 2,

        /// <summary>
        /// 稍后需要合并
        /// </summary>
        LaterMerge = 3,

        /// <summary>
        /// 已手动合并
        /// </summary>
        ManuallyMerged = 4
    }
}
