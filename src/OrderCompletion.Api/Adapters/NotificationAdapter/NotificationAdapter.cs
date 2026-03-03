using OrderCompletion.Api.Ports;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace OrderCompletion.Api.Adapters.NotificationAdapter;

public static class NotificationAdapter
{
    public static void RegisterNotificationAdapter(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(nameof(NotificationSettings)).Get<NotificationSettings>()
                       ?? throw new InvalidOperationException("NotificationSettings is missing from configuration.");

        var retryPipeline = new ResiliencePipelineBuilder()
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,                          
                MinimumThroughput = 4,                       
                SamplingDuration = TimeSpan.FromSeconds(30), 
                BreakDuration = TimeSpan.FromSeconds(15),    
                ShouldHandle = new PredicateBuilder()
                    .Handle<HttpRequestException>()
                    .Handle<NotificationException>()
            })
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                ShouldHandle = new PredicateBuilder()
                    .Handle<HttpRequestException>()
                    .Handle<NotificationException>()
            })
            .Build();

        services.AddSingleton(retryPipeline);

        services.AddHttpClient<INotificationClient, NotificationClient>(client =>
        {
            client.BaseAddress = new Uri(settings.BaseUrl);
        });
    }
}