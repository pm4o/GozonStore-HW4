using Microsoft.EntityFrameworkCore;

namespace OrdersService.Infrastructure.Persistence;

public sealed class OrdersDbInitializer
{
    private readonly IDbContextFactory<OrdersDbContext> _factory;

    public OrdersDbInitializer(IDbContextFactory<OrdersDbContext> factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var attempts = 0;

        while (true)
        {
            attempts++;

            try
            {
                await using var db = await _factory.CreateDbContextAsync(cancellationToken);
                await db.Database.EnsureCreatedAsync(cancellationToken);
                return;
            }
            catch when (attempts < 60 && !cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }
    }
}
