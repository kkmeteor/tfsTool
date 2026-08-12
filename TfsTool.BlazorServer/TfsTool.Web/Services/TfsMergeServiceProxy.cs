using TfsTool.Core.Models;
using TfsTool.Core.Services;

namespace TfsTool.Web.Services
{
    public class TfsMergeServiceProxy : ITfsMergeService
    {
        private readonly ITfsApiClient _apiClient;
        private readonly IConfiguration _configuration;

        public TfsMergeServiceProxy(ITfsApiClient apiClient, IConfiguration configuration)
        {
            _apiClient = apiClient;
            _configuration = configuration;
        }

        public async Task<List<ChangesetInfo>> GetMergeCandidateInfosAsync(string sourcePath, string targetPath)
        {
            var request = new MergeCandidatesRequest
            {
                TfsUrl = _configuration["TfsUrl"] ?? "",
                SourcePath = sourcePath,
                TargetPath = targetPath
            };

            return await _apiClient.GetMergeCandidatesAsync(request);
        }
    }
}
