using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Salto.Api.Infrastructure.Redis;

public interface IRedisConnectionFactory
{
    bool Enabled { get; }
    Task<IConnectionMultiplexer?> GetConnectionAsync(CancellationToken cancellationToken = default);
}

public sealed class RedisConnectionFactory(
    IConfiguration configuration,
    IOptions<RedisOptions> options,
    ILogger<RedisConnectionFactory> logger) : IRedisConnectionFactory, IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnectionMultiplexer? _connection;

    public bool Enabled => options.Value.Enabled && !string.IsNullOrWhiteSpace(ConnectionString);

    private string? ConnectionString => configuration.GetConnectionString("Redis");

    public async Task<IConnectionMultiplexer?> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (!Enabled)
        {
            return null;
        }

        if (_connection is { IsConnected: true })
        {
            return _connection;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection is { IsConnected: true })
            {
                return _connection;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync().ConfigureAwait(false);
                _connection = null;
            }

            var config = ConfigurationOptions.Parse(ConnectionString!);
            config.AbortOnConnectFail = false;

            _connection = await ConnectionMultiplexer.ConnectAsync(config).ConfigureAwait(false);
            logger.LogInformation("Conexao com Redis estabelecida em {Endpoints}.", string.Join(", ", config.EndPoints));
            return _connection;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nao foi possivel conectar ao Redis. O sistema deve degradar para o Postgres.");
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync().ConfigureAwait(false);
        }

        _gate.Dispose();
    }
}
