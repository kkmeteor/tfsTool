using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

namespace TfsTool.ApiService.Controllers
{
    /// <summary>
    /// 通知代理控制器，转发钉钉通知请求
    /// </summary>
    [ApiController]
    [Route("api/notification")]
    public class NotificationController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<NotificationController> _logger;

        public NotificationController(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<NotificationController> logger)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>
        /// 发送钉钉通知
        /// </summary>
        [HttpPost("dingtalk")]
        public async Task<IActionResult> SendDingTalkNotification([FromBody] DingTalkRequest request)
        {
            try
            {
                var webhookUrl = _configuration["DingTalkWebhookUrl"] ?? "";
                var secret = _configuration["DingTalkSecret"] ?? "";

                if (string.IsNullOrEmpty(webhookUrl))
                {
                    return BadRequest(new { Success = false, Message = "钉钉 Webhook 未配置" });
                }

                if (string.IsNullOrEmpty(request?.Content))
                {
                    return BadRequest(new { Success = false, Message = "通知内容不能为空" });
                }

                var url = webhookUrl;

                // 如果有密钥，计算签名
                if (!string.IsNullOrEmpty(secret))
                {
                    long timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                    string stringToSign = $"{timestamp}\n{secret}";
                    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
                    byte[] signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(stringToSign));
                    string signature = Convert.ToBase64String(signatureBytes);
                    signature = Uri.EscapeDataString(signature);
                    url = $"{url}&timestamp={timestamp}&sign={signature}";
                }

                var message = new
                {
                    msgtype = "text",
                    text = new { content = request.Content }
                };

                var client = _httpClientFactory.CreateClient();
                var json = System.Text.Json.JsonSerializer.Serialize(message);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    return Ok(new { Success = true, Message = "通知发送成功" });
                }
                else
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("钉钉通知发送失败: {StatusCode}, {Body}", response.StatusCode, responseBody);
                    return StatusCode((int)response.StatusCode, new { Success = false, Message = $"钉钉通知发送失败: {response.StatusCode}" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "发送钉钉通知异常");
                return StatusCode(500, new { Success = false, Message = ex.Message });
            }
        }
    }

    /// <summary>
    /// 钉钉通知请求
    /// </summary>
    public class DingTalkRequest
    {
        public string? Content { get; set; }
    }
}
