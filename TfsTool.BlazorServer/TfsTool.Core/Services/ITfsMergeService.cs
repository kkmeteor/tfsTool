namespace TfsTool.Core.Services;

public interface ITfsMergeService
{
    Task<List<Models.ChangesetInfo>> GetMergeCandidateInfosAsync(string sourcePath, string targetPath);
}
