namespace TfsTool.Core.Models;

public class ChangesetInfo
{
    public string Id { get; set; } = string.Empty;
    public string Submitter { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Reviewer { get; set; } = string.Empty;
    public string StoryOrBugId { get; set; } = string.Empty;

    /// <summary>
    /// 合并状态（本地存储）
    /// </summary>
    public ChangesetMergeStatus MergeStatus { get; set; } = ChangesetMergeStatus.Pending;
}