namespace TfsTool.Core.Services;

public class DingdingNotificationService : INotificationService
{
    private readonly string _webhookUrl;

    public DingdingNotificationService(string webhookUrl)
    {
        _webhookUrl = webhookUrl;
    }

    public async Task SendNotificationAsync(string content)
    {
        using var client = new HttpClient();
        var message = new
        {
            msgtype = "text",
            text = new { content }
        };

        var json = System.Text.Json.JsonSerializer.Serialize(message);
        var response = await client.PostAsync(_webhookUrl,
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        response.EnsureSuccessStatusCode();
    }
}