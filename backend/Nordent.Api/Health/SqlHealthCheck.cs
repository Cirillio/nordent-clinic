using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Nordent.Api.Health;

// Отдельное соединение ограничивает ожидание недоступного сервера только для пробы.
public sealed class SqlHealthCheck(IConfiguration configuration) : IHealthCheck
{
    // Проверяем целевую базу без повторных попыток драйвера и устаревших соединений из пула.
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var options = new SqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection"))
        {
            ConnectTimeout = 2,
            ConnectRetryCount = 0,
            Pooling = false
        };
        await using var connection = new SqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT 1", connection) { CommandTimeout = 1 };
        await command.ExecuteScalarAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
