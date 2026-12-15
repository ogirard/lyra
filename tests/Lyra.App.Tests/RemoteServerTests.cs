using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using Lyra.App.Remote;
using Lyra.Core.Remote;

namespace Lyra.App.Tests;

public sealed class RemoteServerTests
{
    private sealed class FakeHandler : IRemoteHandler
    {
        public ConcurrentQueue<RemoteCommand> Commands { get; } = new();
        public string Key => "secret-key";
        public string Hello => """{"type":"hello","lang":"de","texts":{"live.blank":"Leer"}}""";
        public string Snapshot => """{"type":"state","live":false}""";
        public byte[]? Preview => null;

        public void Execute(RemoteCommand command) => Commands.Enqueue(command);
    }

    private static async Task<(RemoteServer Server, FakeHandler Handler)> Start()
    {
        var handler = new FakeHandler();
        var server = new RemoteServer(handler);
        await server.StartAsync(IPAddress.Loopback, 0);
        return (server, handler);
    }

    private static async Task<ClientWebSocket> Connect(int port, string key)
    {
        var socket = new ClientWebSocket();
        await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/ws"), CancellationToken.None);
        await Send(socket, $$"""{"key":"{{key}}"}""");
        return socket;
    }

    private static Task Send(WebSocket socket, string text) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, default);

    private static async Task<string?> Receive(WebSocket socket)
    {
        var buffer = new byte[8192];
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var result = await socket.ReceiveAsync(buffer, cancel.Token);
        return result.MessageType == WebSocketMessageType.Close
            ? null
            : Encoding.UTF8.GetString(buffer, 0, result.Count);
    }

    [Fact]
    public async Task A_phone_with_a_wrong_key_gets_no_state()
    {
        var (server, _) = await Start();
        await using var _server = server;
        using var socket = await Connect(server.Port, "wrong");

        Assert.Null(await Receive(socket));
        Assert.Equal(WebSocketCloseStatus.PolicyViolation, socket.CloseStatus);
        Assert.Equal(0, server.ClientCount);
    }

    [Fact]
    public async Task A_phone_with_the_key_gets_the_texts_and_the_state_and_sends_commands()
    {
        var (server, handler) = await Start();
        await using var _server = server;
        using var socket = await Connect(server.Port, handler.Key);

        Assert.Contains("\"hello\"", await Receive(socket));
        Assert.Contains("\"state\"", await Receive(socket));

        server.Publish("""{"type":"state","live":true}""");
        Assert.Contains("\"live\":true", await Receive(socket));

        await Send(socket, """{"cmd":"anchor","index":2}""");
        await Send(socket, """{"cmd":"format-disk"}""");
        await Send(socket, """{"cmd":"blank"}""");
        for (var i = 0; i < 100 && handler.Commands.Count < 2; i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        Assert.Equal(
            [new RemoteCommand("anchor", 2), new RemoteCommand("blank")],
            handler.Commands.ToArray()
        );
    }

    [Fact]
    public async Task The_page_holds_the_texts_but_not_the_key()
    {
        var (server, handler) = await Start();
        await using var _server = server;
        using var http = new HttpClient();

        var page = await http.GetStringAsync(
            $"http://127.0.0.1:{server.Port}/",
            TestContext.Current.CancellationToken
        );

        Assert.Contains("\"live.blank\":\"Leer\"", page);
        Assert.DoesNotContain(handler.Key, page);
        foreach (var file in new[] { "tokens.css", "icon.png", "inter.woff2" })
        {
            var answer = await http.GetAsync(
                $"http://127.0.0.1:{server.Port}/{file}",
                TestContext.Current.CancellationToken
            );
            Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        }
    }
}
