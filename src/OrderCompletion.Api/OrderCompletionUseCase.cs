using OrderCompletion.Api.Ports;

namespace OrderCompletion.Api;

public class OrderCompletionUseCase : IOrderCompletionUseCase
{
    private readonly IOrderCompletionRepository _orderCompletionRepository;
    private readonly INotificationClient _notificationClient;
    private readonly ILogger<OrderCompletionUseCase> _logger;
    private const int CompletionThresholdMonths = 6;

    public OrderCompletionUseCase(
        IOrderCompletionRepository orderCompletionRepository,
        INotificationClient notificationClient,
        ILogger<OrderCompletionUseCase> logger)
    {
        _orderCompletionRepository = orderCompletionRepository;
        _notificationClient = notificationClient;
        _logger = logger;
    }

    public async Task CompleteOrdersAsync(IReadOnlyCollection<int> orderIds)
    {
        foreach (var orderId in orderIds)
        {
            try
            {
                var order = await _orderCompletionRepository.GetOrderByIdAsync(orderId);

                if (order == null)
                {
                    _logger.LogWarning("Order with id {OrderId} not found", orderId);
                    continue;
                }

                if (!order.CanBeCompleted(CompletionThresholdMonths))
                    continue;

                await _notificationClient.OrderCompletedAsync(orderId);

                await _orderCompletionRepository.CompleteOrderAsync(orderId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Order with id {OrderId} failed", orderId);
            }
        }
    }
}