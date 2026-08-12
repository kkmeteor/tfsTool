using System;

namespace TfsTool.Core.Models
{
    /// <summary>
    /// 变更集状态信息
    /// </summary>
    public class ChangesetStatusInfo
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 变更集ID
        /// </summary>
        public string ChangesetId { get; set; } = string.Empty;

        /// <summary>
        /// 源项目路径
        /// </summary>
        public string SourceProjectPath { get; set; } = string.Empty;

        /// <summary>
        /// 目标项目路径
        /// </summary>
        public string TargetProjectPath { get; set; } = string.Empty;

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

        /// <summary>
        /// 提交者
        /// </summary>
        public string? Submitter { get; set; }

        /// <summary>
        /// 变更集描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 最后更新时间
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// 操作人
        /// </summary>
        public string? Operator { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public string? Remark { get; set; }
    }
}
