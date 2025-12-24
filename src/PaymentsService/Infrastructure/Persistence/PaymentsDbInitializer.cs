using Microsoft.EntityFrameworkCore;

namespace PaymentsService.Infrastructure.Persistence;

public sealed class PaymentsDbInitializer
{
    private readonly IDbContextFactory<PaymentsDbContext> _factory;

    public PaymentsDbInitializer(IDbContextFactory<PaymentsDbContext> factory)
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
