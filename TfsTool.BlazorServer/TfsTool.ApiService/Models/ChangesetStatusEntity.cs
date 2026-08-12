using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using TfsTool.Core.Models;

namespace TfsTool.ApiService.Models
{
    /// <summary>
    /// 变更集状态数据库实体
    /// </summary>
    [Table("ChangesetStatus")]
    public class ChangesetStatusEntity
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// 变更集ID
        /// </summary>
        [Required]
        [MaxLength(50)]
        public string ChangesetId { get; set; } = string.Empty;

        /// <summary>
        /// 源项目路径
        /// </summary>
        [Required]
        [MaxLength(500)]
        public string SourceProjectPath { get; set; } = string.Empty;

        /// <summary>
        /// 目标项目路径
        /// </summary>
        [Required]
        [MaxLength(500)]
        public string TargetProjectPath { get; set; } = string.Empty;

        /// <summary>
        /// 合并状态
        /// </summary>
        public ChangesetMergeStatus Status { get; set; } = ChangesetMergeStatus.Pending;

        /// <summary>
        /// 提交者
        /// </summary>
        [MaxLength(200)]
        public string? Submitter { get; set; }

        /// <summary>
        /// 变更集描述
        /// </summary>
        [MaxLength(2000)]
        public string? Description { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// 最后更新时间
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// 操作人
        /// </summary>
        [MaxLength(200)]
        public string? Operator { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        [MaxLength(1000)]
        public string? Remark { get; set; }
    }
}
