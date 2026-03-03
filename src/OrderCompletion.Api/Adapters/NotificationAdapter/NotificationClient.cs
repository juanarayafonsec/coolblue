using OrderCompletion.Api.Ports;
using Polly;

namespace OrderCompletion.Api.Adapters.NotificationAdapter;

public class NotificationClient : INotificationClient
{
    private readonly HttpClient _httpClient;
    private readonly ResiliencePipeline _retryPipeline;

    public NotificationClient(HttpClient httpClient, ResiliencePipeline retryPipeline)
    {
        _httpClient = httpClient;
        _retryPipeline = retryPipeline;
    }

    public async Task OrderCompletedAsync(int orderId)
    {
        await _retryPipeline.ExecuteAsync(async cancellationToken  =>
        {
            var response = await _httpClient.GetAsync($"/notify/{orderId}", cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new NotificationException(
                    $"Notification failed for order {orderId} with status {response.StatusCode}");
        });
    }
}