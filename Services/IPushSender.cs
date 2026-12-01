namespace Registration.Web.Services;

public interface IPushSender
{
    Task SendAsync(string userKey, string title, string body);
}
