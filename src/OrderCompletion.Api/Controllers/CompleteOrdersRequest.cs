namespace OrderCompletion.Api.Controllers;

public record CompleteOrdersRequest(IReadOnlyCollection<int> OrderIds);