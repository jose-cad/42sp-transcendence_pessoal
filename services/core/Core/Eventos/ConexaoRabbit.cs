using RabbitMQ.Client;

namespace Core.Eventos;

// Uma conexão TLS com o RabbitMQ para o processo todo. O certificado do servidor é conferido
// contra a CA do projeto: o .NET no Linux lê a CA da variável SSL_CERT_FILE.
public sealed class ConexaoRabbit(IConfiguration config, ILogger<ConexaoRabbit> log) : IAsyncDisposable
{
    private readonly SemaphoreSlim _trava = new(1, 1);
    private IConnection? _conexao;

    public async Task<IConnection> ObterAsync(CancellationToken ct)
    {
        await _trava.WaitAsync(ct);
        try
        {
            if (_conexao is null)
            {
                var host = config["RabbitMQ:Host"] ?? throw new InvalidOperationException("RabbitMQ:Host não configurado");
                var fabrica = new ConnectionFactory
                {
                    HostName = host,
                    Port = int.Parse(config["RabbitMQ:Porta"] ?? "5671"),
                    UserName = config["RabbitMQ:Usuario"] ?? throw new InvalidOperationException("RabbitMQ:Usuario não configurado"),
                    Password = config["RabbitMQ:Senha"] ?? throw new InvalidOperationException("RabbitMQ:Senha não configurado"),
                    Ssl = new SslOption { Enabled = true, ServerName = host },
                };
                _conexao = await fabrica.CreateConnectionAsync(ct);
                log.LogInformation("Conectado ao RabbitMQ em {Host}", host);
            }
            return _conexao;
        }
        finally
        {
            _trava.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_conexao is not null) await _conexao.DisposeAsync();
        _trava.Dispose();
    }
}
