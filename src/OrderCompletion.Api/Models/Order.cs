namespace OrderCompletion.Api.Models;

public class Order
{
    public int Id { get; set; }
    public DateTime OrderDate { get; set; }
    public OrderState OrderState { get; set; }
    public IReadOnlyCollection<OrderLine> OrderLines { get; set; } = Array.Empty<OrderLine>();

    /// <summary>
    /// Returns true if this order is eligible for completion:
    /// not already finished, all lines fully delivered, and placed
    /// at least <paramref name="thresholdMonths"/> months ago.
    /// </summary>
    public bool CanBeCompleted(int thresholdMonths)
    {
        if (OrderState == OrderState.Finished)
            return false;

        var isOldEnough = OrderDate <= DateTime.UtcNow.AddMonths(-thresholdMonths);

        var isFullyDelivered = OrderLines.All(line => line.DeliveredQuantity.HasValue &&
                                                      line.DeliveredQuantity == line.OrderedQuantity);

        return isOldEnough && isFullyDelivered;
    }
}