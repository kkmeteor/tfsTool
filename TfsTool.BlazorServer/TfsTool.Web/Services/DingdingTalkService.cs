using System;
using System.Configuration;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using TfsTool.Core.Services;
namespace TfsTool.Web.Services
{
    public class DingdingTalkService : INotificationService
    {
        private readonly IConfiguration _configuration;

        public DingdingTalkService(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        /// <summary>
        /// 发送钉钉通知
        /// </summary>
        public async Task SendNotificationAsync(string content)
        {
            string url = _configuration.GetValue<string>("DingTalkWebhookUrl", "");
            string _dingTalkSecret = _configuration.GetValue<string>("DingTalkSecret", "");
            if (string.IsNullOrEmpty(url))
                return;

            try
            {
                using (var httpClient = new HttpClient())
                {
                    // 如果有密钥，计算签名
                    if (!string.IsNullOrEmpty(_dingTalkSecret))
                    {
                        long timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                        string stringToSign = $"{timestamp}\n{_dingTalkSecret}";
                        var hmac = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(_dingTalkSecret));
                        byte[] signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(stringToSign));
                        string signature = Convert.ToBase64String(signatureBytes);
                        signature = System.Net.WebUtility.UrlEncode(signature);
                        url = $"{url}&timestamp={timestamp}&sign={signature}";
                    }

                    // 构建消息内容
                    var message = new
                    {
                        msgtype = "text",
                        text = new
                        {
                            content = content
                        }
                    };

                    // 发送请求
                    var json = Newtonsoft.Json.JsonConvert.SerializeObject(message);
                    var response = await httpClient.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

                    if (!response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"钉钉通知发送失败: {response.StatusCode}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发送钉钉通知时出错: {ex.Message}");
            }
        }

    }

}
