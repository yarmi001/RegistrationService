namespace Registration.Web.Services;

public interface ISmsSender
{
    Task SendAsync(string phone, string message);
}
