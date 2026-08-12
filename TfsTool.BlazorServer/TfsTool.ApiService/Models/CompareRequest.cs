using System;

namespace TfsTool.ApiService.Models
{
    /// <summary>
    /// TFS 比较请求（代理转发用）
    /// </summary>
    public class CompareRequest
    {
        public string? TfsUrl { get; set; }
        public string? SourceProjectPath { get; set; }
        public string? SourceProjectName { get; set; }
        public string? TargetProjectPath { get; set; }
        public string? TargetProjectName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
