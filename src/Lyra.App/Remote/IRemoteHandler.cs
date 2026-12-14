using Lyra.Core.Remote;

namespace Lyra.App.Remote;

/// <summary>
/// What the remote server asks the app. The server calls it from its own threads, so each member
/// must be safe on any thread.
/// </summary>
public interface IRemoteHandler
{
    /// <summary>The secret key that a phone must send first.</summary>
    string Key { get; }

    /// <summary>The first message to a phone: the UI texts. JSON.</summary>
    string Hello { get; }

    /// <summary>The state of the live zone. JSON.</summary>
    string Snapshot { get; }

    /// <summary>The last preview picture (PNG), or null.</summary>
    byte[]? Preview { get; }

    /// <summary>Does the command on the UI thread.</summary>
    void Execute(RemoteCommand command);
}
