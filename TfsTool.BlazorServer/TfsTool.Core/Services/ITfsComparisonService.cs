namespace TfsTool.Core.Services;

public interface ITfsComparisonService
{
    Task<Models.CompareResult> CompareChangesetsAsync(
        string sourceProjectPath,
        string sourceProjectName,
        string targetProjectPath,
        string targetProjectName,
        DateTime? startDate = null,
        DateTime? endDate = null,
        IProgress<string>? progress = null);

    Task<List<Models.ProjectInfo>> LoadProjectsFromConfig(string projectsConfig);

    Task<List<Models.ChangesetInfo>> GetChangesetHistoryAsync(
        string sourcePath,
        DateTime? startDate = null,
        DateTime? endDate = null);
}
