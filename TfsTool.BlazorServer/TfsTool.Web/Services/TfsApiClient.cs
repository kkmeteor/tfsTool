using System.Net.Http;
using System.Text;
using System.Text.Json;
using TfsTool.Core.Models;

namespace TfsTool.Web.Services
{
    public interface ITfsApiClient
    {
        Task<CompareResult> CompareChangesetsAsync(CompareRequest request);
        Task<CompareResult> CompareChangesetsWithStatusAsync(CompareRequest request);
        Task<List<ChangesetInfo>> GetMergeCandidatesAsync(MergeCandidatesRequest request);
        Task<List<ProjectInfo>> GetProjectsAsync(string config, string tfsUrl);
        Task<List<ChangesetInfo>> GetChangesetHistoryAsync(ChangesetHistoryRequest request);
        Task<bool> HealthCheckAsync();
    }

    public class TfsApiClient : ITfsApiClient
    {
        private readonly HttpClient _httpClient;

        public TfsApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CompareResult> CompareChangesetsAsync(CompareRequest request)
        {
            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("api/tfs/compare", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CompareResult>(responseJson, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            }) ?? new CompareResult();
        }

        public async Task<CompareResult> CompareChangesetsWithStatusAsync(CompareRequest request)
        {
            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("api/tfs/comparewithstatus", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CompareResult>(responseJson, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            }) ?? new CompareResult();
        }

        public async Task<List<ChangesetInfo>> GetMergeCandidatesAsync(MergeCandidatesRequest request)
        {
            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("api/tfs/mergecandidates", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<ChangesetInfo>>(responseJson, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            }) ?? new List<ChangesetInfo>();
        }

        public async Task<List<ProjectInfo>> GetProjectsAsync(string config, string tfsUrl)
        {
            var response = await _httpClient.GetAsync($"api/tfs/projects?config={Uri.EscapeDataString(config)}&tfsUrl={Uri.EscapeDataString(tfsUrl)}");
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<ProjectInfo>>(responseJson, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            }) ?? new List<ProjectInfo>();
        }

        public async Task<List<ChangesetInfo>> GetChangesetHistoryAsync(ChangesetHistoryRequest request)
        {
            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("api/changesethistory/query", content);
            response.EnsureSuccessStatusCode();
            
            var responseJson = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<ChangesetInfo>>(responseJson, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            }) ?? new List<ChangesetInfo>();
        }

        public async Task<bool> HealthCheckAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/tfs/health");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }

    public class ChangesetHistoryRequest
    {
        public string TfsUrl { get; set; } = "";
        public string SourcePath { get; set; } = "";
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class CompareRequest
    {
        public string TfsUrl { get; set; } = "";
        public string SourceProjectPath { get; set; } = "";
        public string SourceProjectName { get; set; } = "";
        public string TargetProjectPath { get; set; } = "";
        public string TargetProjectName { get; set; } = "";
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class MergeCandidatesRequest
    {
        public string TfsUrl { get; set; } = "";
        public string SourcePath { get; set; } = "";
        public string TargetPath { get; set; } = "";
    }
}
