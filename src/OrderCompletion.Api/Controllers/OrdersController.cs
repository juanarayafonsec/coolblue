using Microsoft.AspNetCore.Mvc;
using OrderCompletion.Api.Ports;

namespace OrderCompletion.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderCompletionUseCase _usecase;

    public OrdersController(IOrderCompletionUseCase usecase)
    {
        _usecase = usecase;
    }

    [HttpPost(Name = "Complete")]
    public async Task<ActionResult>Complete([FromBody] CompleteOrdersRequest request)
    {
        await _usecase.CompleteOrdersAsync(request.OrderIds);

        return Ok();
    }
}