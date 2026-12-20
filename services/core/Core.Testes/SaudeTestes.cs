using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Core.Testes;

public class SaudeTestes : IClassFixture<FabricaCore>
{
    private readonly HttpClient _cliente;

    public SaudeTestes(FabricaCore fabrica) => _cliente = fabrica.CreateClient();

    [Fact]
    public async Task Saude_responde_200_com_status_ok()
    {
        var resposta = await _cliente.GetAsync("/api/saude");
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", json.GetProperty("status").GetString());
    }
}
