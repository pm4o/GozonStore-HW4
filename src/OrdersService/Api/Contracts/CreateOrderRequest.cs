namespace OrdersService.Api.Contracts;

public sealed record CreateOrderRequest(long Amount, string Description);
