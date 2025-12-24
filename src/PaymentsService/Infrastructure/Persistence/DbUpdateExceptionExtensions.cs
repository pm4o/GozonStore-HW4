using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PaymentsService.Infrastructure.Persistence;

public static class DbUpdateExceptionExtensions
{
    public static bool IsUniqueViolation(this DbUpdateException ex)
        => ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation;
}
