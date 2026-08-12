namespace TfsTool.Core.Services;

public interface INotificationService
{
    Task SendNotificationAsync(string content);
}