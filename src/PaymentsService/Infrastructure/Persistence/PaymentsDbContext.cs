using Microsoft.EntityFrameworkCore;

namespace PaymentsService.Infrastructure.Persistence;

public sealed class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options)
    {
    }

    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();
    public DbSet<InboxMessageEntity> InboxMessages => Set<InboxMessageEntity>();
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
    public DbSet<PaymentOperationEntity> PaymentOperations => Set<PaymentOperationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountEntity>(b =>
        {
            b.ToTable("accounts");
            b.HasKey(x => x.Id);
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.Balance).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.UserId).IsUnique();
        });

        modelBuilder.Entity<InboxMessageEntity>(b =>
        {
            b.ToTable("inbox_messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.ReceivedAt).IsRequired();
        });

        modelBuilder.Entity<OutboxMessageEntity>(b =>
        {
            b.ToTable("outbox_messages");
            b.HasKey(x => x.Id);
            b.Property(x => x.MessageType).IsRequired().HasMaxLength(128);
            b.Property(x => x.Content).IsRequired();
            b.Property(x => x.OccurredAt).IsRequired();
            b.Property(x => x.ProcessedAt);
            b.Property(x => x.Error).HasMaxLength(1024);
            b.HasIndex(x => x.ProcessedAt);
        });

        modelBuilder.Entity<PaymentOperationEntity>(b =>
        {
            b.ToTable("payment_operations");
            b.HasKey(x => x.Id);
            b.Property(x => x.OrderId).IsRequired();
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.Amount).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.FailureReason).HasMaxLength(256);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => x.OrderId).IsUnique();
        });
    }
}
