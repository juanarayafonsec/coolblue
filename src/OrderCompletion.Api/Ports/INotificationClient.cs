namespace OrderCompletion.Api.Ports;

public interface INotificationClient
{
    Task OrderCompletedAsync(int orderId);
}