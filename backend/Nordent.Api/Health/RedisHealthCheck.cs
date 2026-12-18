using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Nordent.Api.Health;

// Проверяет доступность Redis через общее соединение приложения.
public sealed class RedisHealthCheck(IConnectionMultiplexer? redis = null) : IHealthCheck
{
    // При обрыве соединения сразу снимаем готовность, пока клиент восстанавливает связь.
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (redis is null || !redis.IsConnected)
        {
            return HealthCheckResult.Unhealthy();
        }

        await redis.GetDatabase().PingAsync().WaitAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
