using Microsoft.Data.SqlClient;

namespace LisbergThreads.Api.Extensions;

public static class DatabaseStartupExtensions
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    // After a server reboot the API can start before SQL Server has opened the database.
    public static async Task WaitForDatabaseAsync(this WebApplication app)
    {
        // Unpooled: the pool caches connection errors for up to a minute, which would delay startup.
        var connectionString = new SqlConnectionStringBuilder(
            app.Configuration.GetConnectionString("RemoteConnection")) { Pooling = false }.ConnectionString;
        var deadline = DateTime.UtcNow + MaxWait;

        while (true)
        {
            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                return;
            }
            catch (SqlException ex) when (DateTime.UtcNow < deadline)
            {
                app.Logger.LogWarning("Database is not ready (SQL error {Number}); retrying.", ex.Number);
                await Task.Delay(RetryDelay);
            }
        }
    }
}
