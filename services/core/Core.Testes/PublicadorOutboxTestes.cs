using System.Text.Json;
using Core.Dados;
using Core.Eventos;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;

namespace Core.Testes;

// RabbitMQ descartável. No teste não existe o definicoes.json: cada teste declara a exchange e a sua fila.
public class RabbitFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _rabbit = new RabbitMqBuilder("rabbitmq:4.3.9").Build();

    public Task InitializeAsync() => _rabbit.StartAsync();

    public Task<IConnection> ConectarAsync() =>
        new ConnectionFactory { Uri = new Uri(_rabbit.GetConnectionString()) }.CreateConnectionAsync();

    async Task IAsyncLifetime.DisposeAsync() => await _rabbit.DisposeAsync();
}

public class PublicadorOutboxTestes : IClassFixture<FabricaCore>, IClassFixture<RabbitFixture>, IAsyncLifetime
{
    private readonly FabricaCore _fabrica;
    private readonly RabbitFixture _rabbit;
    private IConnection _conexao = null!;
    private IChannel _canal = null!;
    private string _fila = null!;

    public PublicadorOutboxTestes(FabricaCore fabrica, RabbitFixture rabbit)
    {
        _fabrica = fabrica;
        _rabbit = rabbit;
    }

    public async Task InitializeAsync()
    {
        // o publicador para no primeiro evento que falha: cada teste começa com a outbox vazia
        await using (var db = _fabrica.NovoContexto())
            await db.Outbox.ExecuteDeleteAsync();

        _conexao = await _rabbit.ConectarAsync();
        _canal = await _conexao.CreateChannelAsync(new CreateChannelOptions(
            publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
        await _canal.ExchangeDeclareAsync("frota", ExchangeType.Topic, durable: true);
        _fila = (await _canal.QueueDeclareAsync()).QueueName;
        await _canal.QueueBindAsync(_fila, "frota", "teste.evento");
    }

    public async Task DisposeAsync()
    {
        await _canal.DisposeAsync();
        await _conexao.DisposeAsync();
    }

    private async Task<EventoOutbox> GravarPendenteAsync(string nome)
    {
        var evento = EventoOutbox.Criar(nome, Guid.NewGuid(), new { x = 1 }, Guid.NewGuid());
        await using var db = _fabrica.NovoContexto();
        db.Outbox.Add(evento);
        await db.SaveChangesAsync();
        return evento;
    }

    private async Task<int> PublicarAsync()
    {
        await using var db = _fabrica.NovoContexto();
        return await PublicadorOutbox.PublicarPendentesAsync(db, _canal, CancellationToken.None);
    }

    [Fact]
    public async Task Publica_o_pendente_e_marca_enviado()
    {
        var evento = await GravarPendenteAsync("teste.evento");

        Assert.Equal(1, await PublicarAsync());

        var mensagem = await _canal.BasicGetAsync(_fila, autoAck: true);
        Assert.NotNull(mensagem);
        Assert.Equal("teste.evento", mensagem.RoutingKey);
        Assert.Equal(evento.Id.ToString(), mensagem.BasicProperties.MessageId);
        Assert.Equal("application/json", mensagem.BasicProperties.ContentType);
        Assert.Equal(DeliveryModes.Persistent, mensagem.BasicProperties.DeliveryMode);
        using var corpo = JsonDocument.Parse(mensagem.Body.ToArray());
        Assert.Equal(evento.Id, corpo.RootElement.GetProperty("id").GetGuid());
        Assert.Equal(corpo.RootElement.GetProperty("correlacao").GetString(), mensagem.BasicProperties.CorrelationId);

        var gravado = await _fabrica.NovoContexto().Outbox.SingleAsync(e => e.Id == evento.Id);
        Assert.NotNull(gravado.EnviadoEm);
    }

    [Fact]
    public async Task Enviado_nao_e_publicado_de_novo()
    {
        await GravarPendenteAsync("teste.evento");
        Assert.Equal(1, await PublicarAsync());
        Assert.Equal(0, await PublicarAsync());
    }

    [Fact]
    public async Task Evento_sem_fila_ligada_continua_pendente()
    {
        var evento = await GravarPendenteAsync("sem.fila");

        Assert.Equal(0, await PublicarAsync());

        var gravado = await _fabrica.NovoContexto().Outbox.SingleAsync(e => e.Id == evento.Id);
        Assert.Null(gravado.EnviadoEm);
    }

    [Fact]
    public async Task Linha_enviada_ha_mais_de_um_dia_e_apagada()
    {
        var antiga = await GravarPendenteAsync("teste.evento");
        var recente = await GravarPendenteAsync("teste.evento");
        await using (var db = _fabrica.NovoContexto())
        {
            var agora = DateTimeOffset.UtcNow;
            await db.Outbox.Where(e => e.Id == antiga.Id).ExecuteUpdateAsync(s => s.SetProperty(e => e.EnviadoEm, agora.AddHours(-25)));
            await db.Outbox.Where(e => e.Id == recente.Id).ExecuteUpdateAsync(s => s.SetProperty(e => e.EnviadoEm, agora.AddHours(-1)));
        }

        Assert.Equal(0, await PublicarAsync());

        await using var depois = _fabrica.NovoContexto();
        Assert.False(await depois.Outbox.AnyAsync(e => e.Id == antiga.Id));
        Assert.True(await depois.Outbox.AnyAsync(e => e.Id == recente.Id));
    }
}
