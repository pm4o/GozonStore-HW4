namespace PaymentsService.Infrastructure.Persistence;

public sealed class AccountEntity
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public long Balance { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
