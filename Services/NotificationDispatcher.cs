using Registration.Web.Domain;

namespace Registration.Web.Services;

public class NotificationDispatcher(
    INotificationSender email,
    ISmsSender sms,
    IPushSender push)
{
    public async Task SendAsync(EventRegistration reg, string subject, string body)
    {
        switch (reg.PreferredChannel)
        {
            case NotificationChannel.Sms:
                await sms.SendAsync(reg.Phone, $"{subject}: {body}");
                break;
            case NotificationChannel.Push:
                await push.SendAsync(reg.UserId ?? reg.Email, subject, body);
                break;
            default:
                await email.SendAsync(reg.Email, subject, body);
                break;
        }
    }
}
