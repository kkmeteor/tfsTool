using System.Text;
using Newtonsoft.Json;

namespace TfsTool.ApiService.Services
{
    /// <summary>
    /// TFS API 代理服务，将 TFS 操作请求转发到 TfsService
    /// </summary>
    public class TfsApiProxyService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<TfsApiProxyService> _logger;

        public TfsApiProxyService(IHttpClientFactory httpClientFactory, ILogger<TfsApiProxyService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>
        /// 转发 POST 请求到 TfsService
        /// </summary>
        public async Task<string?> PostAsync(string path, object requestBody)
        {
            var client = _httpClientFactory.CreateClient("TfsService");
            var json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _logger.LogInformation("代理请求: POST {Path}，请求体: {Body}", path, json);

            var response = await client.PostAsync(path, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("代理响应: {StatusCode}，响应体长度: {Length}",
                response.StatusCode, responseBody.Length);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("TfsService 返回错误: {StatusCode} - {Body}",
                    response.StatusCode, responseBody);
                throw new HttpRequestException($"TfsService 请求失败: {response.StatusCode}");
            }

            return responseBody;
        }

        /// <summary>
        /// 转发 GET 请求到 TfsService
        /// </summary>
        public async Task<string?> GetAsync(string path)
        {
            var client = _httpClientFactory.CreateClient("TfsService");

            _logger.LogInformation("代理请求: GET {Path}", path);

            var response = await client.GetAsync(path);
            var responseBody = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("代理响应: {StatusCode}，响应体长度: {Length}",
                response.StatusCode, responseBody.Length);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("TfsService 返回错误: {StatusCode} - {Body}",
                    response.StatusCode, responseBody);
                throw new HttpRequestException($"TfsService 请求失败: {response.StatusCode}");
            }

            return responseBody;
        }
    }
}
