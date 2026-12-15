using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Lyra.Core.Diagnostics;
using Lyra.Core.Remote;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Lyra.App.Remote;

/// <summary>
/// The web server of the phone remote. It gives the phone page and holds one WebSocket for each
/// phone. A phone sends the secret key first. Then the server sends the texts, the state and the
/// preview, and reads commands. It only runs while Lyra runs.
/// </summary>
public sealed class RemoteServer : IAsyncDisposable
{
    private const int MaxMessage = 4096;
    private static readonly TimeSpan KeyTimeout = TimeSpan.FromSeconds(10);

    private readonly IRemoteHandler _handler;
    private readonly ConcurrentDictionary<Guid, Client> _clients = new();
    private WebApplication? _app;

    public RemoteServer(IRemoteHandler handler) => _handler = handler;

    /// <summary>The port that the server listens on (useful with port 0).</summary>
    public int Port { get; private set; }

    public int ClientCount => _clients.Count;

    /// <summary>A phone connected or disconnected. Comes on a server thread.</summary>
    public event EventHandler? ClientsChanged;

    /// <summary>Starts the server. <paramref name="address"/> is Any for the network, Loopback for tests.</summary>
    public async Task StartAsync(IPAddress address, int port)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(address, port));
        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });
        app.MapGet("/", () =>
            Results.Content(
                PageText().Replace("/*HELLO*/null", _handler.Hello, StringComparison.Ordinal),
                "text/html; charset=utf-8"
            )
        );
        app.MapGet("/tokens.css", () => Page("Lyra.Remote.tokens.css", "text/css; charset=utf-8"));
        app.MapGet("/icon.png", () => Page("Lyra.Remote.icon.png", "image/png"));
        app.MapGet("/inter.woff2", () => Page("Lyra.Remote.inter.woff2", "font/woff2"));
        app.Map("/ws", Accept);
        await app.StartAsync();
        _app = app;
        var bound = app.Services.GetService(typeof(IServer)) is IServer server
            ? server.Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault()
            : null;
        Port = bound is not null ? new Uri(bound).Port : port;
        Log.Info($"Remote server listens on port {Port}.");
    }

    private static string PageText()
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream("Lyra.Remote.remote.html")
            ?? throw new InvalidOperationException("Missing resource remote.html");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static IResult Page(string name, string type)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("Missing resource " + name);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return Results.Bytes(copy.ToArray(), type);
    }

    /// <summary>Sends the state to each phone.</summary>
    public void Publish(string json) =>
        Send(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text);

    /// <summary>Sends a preview picture to each phone.</summary>
    public void PublishPreview(byte[] png) => Send(png, WebSocketMessageType.Binary);

    /// <summary>Disconnects each phone. They must send the new key.</summary>
    public void DropAll()
    {
        foreach (var client in _clients.Values)
        {
            client.Socket.Abort();
        }
    }

    private void Send(byte[] data, WebSocketMessageType type)
    {
        foreach (var client in _clients.Values)
        {
            client.Enqueue(data, type);
        }
    }

    private async Task Accept(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var first = await ReceiveText(socket, KeyTimeout);
        if (first is null || !RemoteKey.Matches(_handler.Key, ReadKey(first)))
        {
            Log.Info("Remote: a phone sent a wrong key.");
            // A wait makes each guess slow.
            await Task.Delay(TimeSpan.FromSeconds(1));
            await Close(socket, WebSocketCloseStatus.PolicyViolation, "key");
            return;
        }
        // The texts go first, so the page can show the state at once.
        var client = new Client(socket);
        client.Enqueue(Encoding.UTF8.GetBytes(_handler.Hello), WebSocketMessageType.Text);
        client.Enqueue(Encoding.UTF8.GetBytes(_handler.Snapshot), WebSocketMessageType.Text);
        if (_handler.Preview is { } png)
        {
            client.Enqueue(png, WebSocketMessageType.Binary);
        }
        var id = Guid.NewGuid();
        _clients[id] = client;
        ClientsChanged?.Invoke(this, EventArgs.Empty);
        Log.Info("Remote: a phone connected.");
        try
        {
            while (await ReceiveText(socket, Timeout.InfiniteTimeSpan) is { } message)
            {
                if (RemoteCommand.Parse(message) is { } command)
                {
                    _handler.Execute(command);
                }
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
        {
            // The phone went away.
        }
        finally
        {
            _clients.TryRemove(id, out _);
            ClientsChanged?.Invoke(this, EventArgs.Empty);
            Log.Info("Remote: a phone disconnected.");
        }
        await Close(socket, WebSocketCloseStatus.NormalClosure, "");
    }

    private static string? ReadKey(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return
                doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("key", out var key)
                && key.ValueKind == JsonValueKind.String
                ? key.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Reads one text message. Returns null when the phone closes, sends too much, or waits too long.
    private static async Task<string?> ReceiveText(WebSocket socket, TimeSpan timeout)
    {
        using var cancel = new CancellationTokenSource(timeout);
        var buffer = new byte[MaxMessage];
        var length = 0;
        try
        {
            while (true)
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer, length, buffer.Length - length),
                    cancel.Token
                );
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;
                }
                length += result.Count;
                if (result.EndOfMessage)
                {
                    return result.MessageType == WebSocketMessageType.Text
                        ? Encoding.UTF8.GetString(buffer, 0, length)
                        : "";
                }
                if (length >= buffer.Length)
                {
                    return null;
                }
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private static async Task Close(WebSocket socket, WebSocketCloseStatus status, string reason)
    {
        if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            try
            {
                using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await socket.CloseAsync(status, reason, cancel.Token);
            }
            catch (Exception ex)
                when (ex
                        is WebSocketException
                            or OperationCanceledException
                            or InvalidOperationException
                )
            {
                // The phone is gone already.
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is { } app)
        {
            _app = null;
            DropAll();
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await app.StopAsync(cancel.Token);
            await app.DisposeAsync();
            Log.Info("Remote server stopped.");
        }
    }

    // One phone. One loop sends the messages in order. Texts wait in a queue. Of the pictures,
    // only the newest waits, so a slow phone skips pictures but never gets an old state.
    private sealed class Client
    {
        private readonly ConcurrentQueue<byte[]> _texts = new();
        private readonly SemaphoreSlim _signal = new(0);
        private byte[]? _picture;

        public Client(WebSocket socket)
        {
            Socket = socket;
            _ = Task.Run(SendLoop);
        }

        public WebSocket Socket { get; }

        public void Enqueue(byte[] data, WebSocketMessageType type)
        {
            if (type == WebSocketMessageType.Binary)
            {
                Interlocked.Exchange(ref _picture, data);
            }
            else
            {
                _texts.Enqueue(data);
            }
            _signal.Release();
        }

        private async Task SendLoop()
        {
            try
            {
                while (Socket.State == WebSocketState.Open)
                {
                    await _signal.WaitAsync(TimeSpan.FromSeconds(1));
                    while (_texts.TryDequeue(out var text))
                    {
                        await SendAsync(text, WebSocketMessageType.Text);
                    }
                    if (Interlocked.Exchange(ref _picture, null) is { } picture)
                    {
                        await SendAsync(picture, WebSocketMessageType.Binary);
                    }
                }
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
            {
                Socket.Abort();
            }
        }

        private async Task SendAsync(byte[] data, WebSocketMessageType type)
        {
            if (Socket.State != WebSocketState.Open)
            {
                return;
            }
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await Socket.SendAsync(data, type, true, cancel.Token);
        }
    }
}
