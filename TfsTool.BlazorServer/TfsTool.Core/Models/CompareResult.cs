namespace TfsTool.Core.Models;

public class CompareResult
{
    public List<ChangesetInfo> Merged { get; set; } = new();
    public List<ChangesetInfo> Unmerged { get; set; } = new();
}