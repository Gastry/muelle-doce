using Microsoft.Data.SqlClient;

namespace MuelleDoce;

internal static class SqlTransactionRetry
{
    // Error 1205 means SQL Server explicitly rolled the victim transaction back.
    // A timeout, broken connection or unknown commit outcome must propagate unchanged.
    public static async Task<T> Run<T>(Func<Task<T>> transaction, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await transaction(); }
            catch (SqlException error) when (error.Number == 1205 && attempt < 3)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(attempt * Random.Shared.Next(40, 100)), ct);
            }
        }
    }
}
