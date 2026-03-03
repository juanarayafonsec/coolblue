using Microsoft.Extensions.Logging;
using Moq;
using OrderCompletion.Api.Models;
using OrderCompletion.Api.Ports;
using Xunit;

namespace OrderCompletion.Api.Unit.Tests.UseCases;

public class OrderCompletionUseCaseTests
{
    private static readonly DateTime Yesterday = DateTime.UtcNow.AddDays(-1);
    private static readonly DateTime Yesteryear = DateTime.UtcNow.AddYears(-1);

    private readonly Mock<IOrderCompletionRepository> _orderCompletionRepository = new();
    private readonly Mock<INotificationClient> _notificationClientMock = new();
    private readonly Mock<ILogger<OrderCompletionUseCase>> _loggerMock = new();

    private readonly IOrderCompletionUseCase _sut;

    public OrderCompletionUseCaseTests()
    {
        _sut = new OrderCompletionUseCase(_orderCompletionRepository.Object, _notificationClientMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task GivenRecentOrder_CompleteOrdersAsync_OrderIsNotCompleted()
    {
        const int orderId = 1;

        SetupRecentOrder(orderId);

        await _sut.CompleteOrdersAsync([orderId]);

        _notificationClientMock.Verify(x => x.OrderCompletedAsync(orderId), Times.Never);
        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(orderId), Times.Never);
    }

    [Fact]
    public async Task GivenOrderIsNotFullyDelivered_CompleteOrdersAsync_OrderIsNotCompleted()
    {
        const int orderId = 2;

        SetupInCompleteOrderAsync(orderId);

       await _sut.CompleteOrdersAsync([orderId]);

        _notificationClientMock.Verify(x => x.OrderCompletedAsync(orderId), Times.Never);
        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(orderId), Times.Never);
    }

    [Fact]
    public async Task GivenOldOrderIsFullyDelivered_CompleteOrdersAsync_OrderCompletedAsync()
    {
        const int orderId = 3;

        SetupOldCompletedOrder(orderId);

       await _sut.CompleteOrdersAsync([orderId]);

        _notificationClientMock.Verify(x => x.OrderCompletedAsync(orderId), Times.Once);
        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(orderId), Times.Once);
    }

    [Fact]
    public async Task GivenMultipleOrders_CompleteOrdersAsync_OnlyOldFullyDeliveredOrdersAreCompleted()
    {
        SetupOldCompletedOrder(1);
        SetupRecentOrder(2);
        SetupOldCompletedOrder(3);
        SetupInCompleteOrderAsync(4);

        await _sut.CompleteOrdersAsync([1, 2, 3, 4]);

        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(1), Times.Once);
        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(3), Times.Once);
        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(It.IsNotIn(1, 3)), Times.Never);
        _notificationClientMock.Verify(x => x.OrderCompletedAsync(1), Times.Once);
        _notificationClientMock.Verify(x => x.OrderCompletedAsync(3), Times.Once);
        _notificationClientMock.Verify(x => x.OrderCompletedAsync(It.IsNotIn(1, 3)), Times.Never);
    }
    
    [Fact]
    public async Task GivenOrderNotFound_CompleteOrders_OrderIsSkippedWithWarning()
    {
        const int orderId = 99;

        _orderCompletionRepository
            .Setup(x => x.GetOrderByIdAsync(orderId))
            .ReturnsAsync((Order?)null);

        await _sut.CompleteOrdersAsync([orderId]);

        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(orderId), Times.Never);
        _notificationClientMock.Verify(x => x.OrderCompletedAsync(orderId), Times.Never);
        _loggerMock.Verify(
            x => x.Log(LogLevel.Warning, It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("99")),
                null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
    
    [Fact]
    public async Task GivenOneOrderFails_CompleteOrders_RemainingOrdersAreStillProcessed()
    {
        const int failingOrderId = 1;
        const int validOrderId = 2;

        _orderCompletionRepository
            .Setup(x => x.GetOrderByIdAsync(failingOrderId))
            .ThrowsAsync(new Exception("DB timeout"));

        SetupOldCompletedOrder(validOrderId);

        await _sut.CompleteOrdersAsync([failingOrderId, validOrderId]);

        _orderCompletionRepository.Verify(x => x.CompleteOrderAsync(validOrderId), Times.Once);
        _notificationClientMock.Verify(x => x.OrderCompletedAsync(validOrderId), Times.Once);
    }

    private void SetupRecentOrder(int orderId)
    {
        _orderCompletionRepository
            .Setup(x => x.GetOrderByIdAsync(orderId))
            .ReturnsAsync(new Order
            {
                Id = orderId,
                OrderDate = Yesterday,
                OrderLines =
                [
                    new OrderLine { ProductId = 1, OrderedQuantity = 10, DeliveredQuantity = 10 }
                ]
            });
    }

    private void SetupInCompleteOrderAsync(int orderId)
    {
        _orderCompletionRepository
            .Setup(x => x.GetOrderByIdAsync(orderId))
            .ReturnsAsync(new Order
            {
                Id = orderId,
                OrderState = OrderState.Submitted,
                OrderDate = Yesteryear,
                OrderLines =
                [
                    new OrderLine { ProductId = 1, OrderedQuantity = 10, DeliveredQuantity = 10 },
                    new OrderLine { ProductId = 2, OrderedQuantity = 10, }
                ]
            });
    }

    private void SetupOldCompletedOrder(int orderId)
    {
        _orderCompletionRepository
            .Setup(x => x.GetOrderByIdAsync(orderId))
            .ReturnsAsync(new Order
            {
                Id = orderId,
                OrderState = OrderState.Submitted,
                OrderDate = Yesteryear,
                OrderLines =
                [
                    new OrderLine { ProductId = 1, OrderedQuantity = 10, DeliveredQuantity = 10 },
                    new OrderLine { ProductId = 2, OrderedQuantity = 2, DeliveredQuantity = 2 }
                ]
            });
    }
}