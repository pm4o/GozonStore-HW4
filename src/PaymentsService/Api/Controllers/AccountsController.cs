using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Api.Contracts;
using PaymentsService.Api.Http;
using PaymentsService.Infrastructure.Persistence;

namespace PaymentsService.Api.Controllers;

[ApiController]
[Route("api/payments/accounts")]
public sealed class AccountsController : ControllerBase
{
    private readonly PaymentsDbContext _db;

    public AccountsController(PaymentsDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!UserIdHeader.TryGetUserId(Request, out var userId))
            return BadRequest("Missing X-User-Id");

        var now = DateTimeOffset.UtcNow;

        _db.Accounts.Add(new AccountEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Balance = 0,
            CreatedAt = now,
            UpdatedAt = now
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return Ok();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Conflict("Account already exists");
        }
    }

    [HttpPost("topup")]
    public async Task<IActionResult> TopUp([FromBody] TopUpRequest request, CancellationToken cancellationToken)
    {
        if (!UserIdHeader.TryGetUserId(Request, out var userId))
            return BadRequest("Missing X-User-Id");

        if (request.Amount <= 0)
            return BadRequest("Amount must be > 0");

        var now = DateTimeOffset.UtcNow;

        var account = await _db.Accounts
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);

        if (account is null)
        {
            return NotFound($"Account for user {userId} not found");
        }

        account.Balance += request.Amount;
        account.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok();
    }

    [HttpGet("balance")]
    public async Task<ActionResult<BalanceResponse>> Balance(CancellationToken cancellationToken)
    {
        if (!UserIdHeader.TryGetUserId(Request, out var userId))
            return BadRequest("Missing X-User-Id");

        var acc = await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (acc is null)
            return NotFound("Account not found");

        return Ok(new BalanceResponse(userId, acc.Balance));
    }
}
