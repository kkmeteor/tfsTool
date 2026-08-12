namespace TfsTool.Core.Models;

public class StatusResponse
{
    public bool Success { get; set; }
    public List<ChangesetInfo> Unmerged { get; set; } = new();
}