using System.IO.Pipes;
using Lyra.Core.Diagnostics;

namespace Lyra.App.Services;

/// <summary>Only one Lyra runs for each user. A second start brings the first window to the front.</summary>
public sealed class SingleInstance : IDisposable
{
    private static readonly string Name = "Lyra-" + Environment.UserName;
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(Mutex mutex) => _mutex = mutex;

    public static event EventHandler? ActivationRequested;

    public static SingleInstance? TryAcquire()
    {
        var mutex = new Mutex(true, "Local\\" + Name, out var created);
        if (!created)
        {
            mutex.Dispose();
            return null;
        }
        var instance = new SingleInstance(mutex);
        _ = Task.Run(instance.Listen);
        return instance;
    }

    public static void ActivateRunning()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", Name, PipeDirection.Out);
            client.Connect(1500);
            client.WriteByte(1);
        }
        catch (Exception ex)
            when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            // The first instance does not answer. Nothing more to do.
        }
    }

    private async Task Listen()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    Name,
                    PipeDirection.In,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous
                );
                await server.WaitForConnectionAsync(_stop.Token);
                server.ReadByte();
                ActivationRequested?.Invoke(this, EventArgs.Empty);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (IOException ex)
            {
                Log.Warn("Single instance pipe: " + ex.Message);
                await Task.Delay(1000);
            }
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
