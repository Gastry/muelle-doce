using Microsoft.Data.SqlClient;

namespace MuelleDoce;

internal static class SqlConnections
{
    // Azure SQL reports 40613 while it resumes. Retry opening the connection
    // before any transaction begins. Commands retain their own retry policies.
    private static readonly SqlRetryLogicBaseProvider ResumePolicy =
        SqlConfigurableRetryFactory.CreateFixedRetryProvider(new SqlRetryLogicOption
        {
            NumberOfTries = 9,
            DeltaTime = TimeSpan.FromSeconds(9),
            MaxTimeInterval = TimeSpan.FromSeconds(10),
            TransientErrors = [40613]
        });

    public static SqlConnection Create(string connectionString) =>
        new(connectionString) { RetryLogicProvider = ResumePolicy };
}
