using System.Net;
using System.Net.Sockets;
using EnvDoctor.Api.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EnvDoctor.Api.Tests;

/// <summary>
/// Prueba el cliente real contra un servidor local que acepta la conexión y nunca responde,
/// para simular un proveedor que tarda más que el tiempo de espera. No sale a Internet.
/// </summary>
public sealed class AiClientTimeoutTests : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly List<TcpClient> _connections = [];
    private readonly CancellationTokenSource _stop = new();

    public AiClientTimeoutTests()
    {
        _listener.Start();
        _ = AcceptForeverAsync();
    }

    private async Task AcceptForeverAsync()
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                var connection = await _listener.AcceptTcpClientAsync(_stop.Token);
                lock (_connections)
                {
                    _connections.Add(connection);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (SocketException)
        {
        }
    }

    private AiClient CreateClient() => new(
        Options.Create(new AiOptions
        {
            BaseUrl = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}",
            ApiKey = "clave-" + "falsa-de-prueba",
            TimeoutSeconds = 1,
        }),
        NullLogger<AiClient>.Instance);

    private static readonly AiRequest Request = new("sistema", "pregunta");

    [Fact]
    public async Task Un_tiempo_de_espera_agotado_se_convierte_en_AiUnavailableException()
    {
        var client = CreateClient();

        // AiUnavailableException es lo que el controlador traduce a 502.
        var error = await Assert.ThrowsAsync<AiUnavailableException>(
            () => client.CompleteAsync(Request, CancellationToken.None));

        Assert.NotNull(error.InnerException);
    }

    [Fact]
    public async Task Si_el_cliente_cancela_la_peticion_la_cancelacion_se_propaga()
    {
        var client = CreateClient();
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.CompleteAsync(Request, cancel.Token));
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
        lock (_connections)
        {
            foreach (var connection in _connections)
            {
                connection.Dispose();
            }
        }

        _stop.Dispose();
    }
}
