using OrdersService.Api.Contracts;
using OrdersService.Infrastructure.Persistence;

namespace OrdersService.Api.Mapping;

public static class OrderMapping
{
    public static OrderResponse ToResponse(OrderEntity e)
        => new(e.Id, e.UserId, e.Amount, e.Description, e.Status, e.CreatedAt, e.UpdatedAt);
}
