using System.Text.Json;
using Contracts.Envelope;
using Contracts.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersService.Api.Contracts;
using OrdersService.Api.Http;
using OrdersService.Api.Mapping;
using OrdersService.Domain;
using OrdersService.Infrastructure.Persistence;

namespace OrdersService.Api.Controllers;

[ApiController]
[Route("api/orders/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly OrdersDbContext _db;

    public OrdersController(OrdersDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (!UserIdHeader.TryGetUserId(Request, out var userId))
            return BadRequest("Missing X-User-Id");

        if (request.Amount <= 0)
            return BadRequest("Amount must be > 0");

        if ((request.Description ?? string.Empty).Length > 512)
            return BadRequest("Description too long");
        
        var now = DateTimeOffset.UtcNow;
        var orderId = Guid.NewGuid();

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var order = new OrderEntity
        {
            Id = orderId,
            UserId = userId,
            Amount = request.Amount,
            Description = request.Description ?? string.Empty,
            Status = OrderStatus.New,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Orders.Add(order);

        var message = new IntegrationMessage<OrderCreatedPayload>(
            MessageId: Guid.NewGuid(),
            MessageType: "OrderCreated",
            OccurredAt: now,
            Payload: new OrderCreatedPayload(orderId, userId, request.Amount, request.Description ?? string.Empty)
        );

        var outbox = new OutboxMessageEntity
        {
            Id = message.MessageId,
            MessageType = message.MessageType,
            Content = JsonSerializer.Serialize(message),
            OccurredAt = message.OccurredAt,
            ProcessedAt = null,
            Error = null
        };

        _db.OutboxMessages.Add(outbox);

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return Ok(OrderMapping.ToResponse(order));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> List(CancellationToken cancellationToken)
    {
        if (!UserIdHeader.TryGetUserId(Request, out var userId))
            return BadRequest("Missing X-User-Id");

        var orders = await _db.Orders
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        return Ok(orders.Select(OrderMapping.ToResponse).ToList());
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderResponse>> Get([FromRoute] Guid orderId, CancellationToken cancellationToken)
    {
        if (!UserIdHeader.TryGetUserId(Request, out var userId))
            return BadRequest("Missing X-User-Id");

        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId, cancellationToken);
        if (order is null)
            return NotFound();

        return Ok(OrderMapping.ToResponse(order));
    }
}
