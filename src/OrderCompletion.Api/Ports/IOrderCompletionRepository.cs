using OrderCompletion.Api.Models;

namespace OrderCompletion.Api.Ports;

public interface IOrderCompletionRepository
{
    Task<Order?> GetOrderByIdAsync(int orderId);

    Task CompleteOrderAsync(int orderId);
}