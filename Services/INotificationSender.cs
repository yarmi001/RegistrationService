namespace Registration.Web.Services;

public interface INotificationSender
{
    Task SendAsync(string to, string subject, string body);
}
