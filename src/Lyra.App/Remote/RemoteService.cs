using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.Core.Diagnostics;
using Lyra.Core.Remote;
using Lyra.Core.Settings;

namespace Lyra.App.Remote;

/// <summary>
/// The phone remote. It starts and stops the <see cref="RemoteServer"/> by the settings, sends
/// each change of the live zone to the phones, and does their commands like a click in the live
/// zone.
/// </summary>
public sealed partial class RemoteService : ObservableObject, IRemoteHandler, IAsyncDisposable
{
    private static readonly PixelSize PreviewSize = new(640, 360);
    private static readonly TimeSpan PreviewPause = TimeSpan.FromMilliseconds(120);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly AppHost _host;
    private readonly LiveViewModel _live;
    private readonly DispatcherTimer _previewTimer;
    private readonly SongCanvas _canvas;
    private RemoteServer? _server;
    private int _port;
    private string _key = "";
    private volatile string _hello = "{}";
    private volatile string _snapshot = "{}";
    private volatile byte[]? _preview;
    private bool _snapshotPending;
    private bool _previewDirty;
    private bool _starting;
    private string? _demoHost;

    public RemoteService(AppHost host, LiveViewModel live)
    {
        _host = host;
        _live = live;
        _canvas = SongCanvas.For(live.State);
        _canvas.ShowIndicator = true;
        _previewTimer = new DispatcherTimer(PreviewPause, DispatcherPriority.Background, (_, _) =>
            OnPreviewTimer()
        );
        host.SettingsChanged += (_, _) => Apply();
        Loc.Instance.LanguageChanged += (_, _) =>
        {
            BuildHello();
            _server?.Publish(_hello);
            ScheduleSnapshot();
        };
        live.PropertyChanged += (_, _) => ScheduleSnapshot();
        live.State.PropertyChanged += OnStateChanged;
        Watch(live.Anchors);
        Watch(live.Slides);
        live.ThemeChoices.CollectionChanged += (_, _) => ScheduleSnapshot();
        NetworkChange.NetworkAddressChanged += (_, _) =>
            Dispatcher.UIThread.Post(() => OnPropertyChanged(string.Empty));
        BuildHello();
        BuildSnapshot();
    }

    /// <summary>The setting: the phone remote is on.</summary>
    public bool IsOn
    {
        get => _demoHost is not null || _host.Settings.RemoteOn;
        set
        {
            if (value != IsOn)
            {
                ActionTrail.Add(value ? "Remote: on" : "Remote: off");
                _host.UpdateSettings(s => s with { RemoteOn = value });
            }
        }
    }

    /// <summary>The setting: the TCP port. A change restarts the server.</summary>
    public decimal? Port
    {
        get => _host.Settings.RemotePort;
        set
        {
            if (
                value is { } port
                && port is >= 1024 and <= 65535
                && (int)port != _host.Settings.RemotePort
            )
            {
                _host.UpdateSettings(s => s with { RemotePort = (int)port });
            }
        }
    }

    /// <summary>The server runs and phones can connect.</summary>
    [ObservableProperty]
    public partial bool IsRunning { get; private set; }

    /// <summary>Why the server does not run, or empty.</summary>
    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    [ObservableProperty]
    public partial int Phones { get; private set; }

    public bool HasError => Error.Length > 0;

    public bool HasPhones => Phones > 0;

    /// <summary>The address of this PC in the local network, for example "http://192.168.1.20:5170".</summary>
    public string Address => $"http://{ShownHost()}:{_port}";

    /// <summary>The address with the key, for the QR code. Empty while the server does not run.</summary>
    public string Url => IsRunning ? RemoteKey.Url(ShownHost(), _port, _key) : "";

    private string ShownHost() => _demoHost ?? LocalAddress();

    /// <summary>
    /// For the screenshot tool: shows the remote as if it runs, with one phone, a sample address
    /// and a random key. It starts no server and ignores the settings.
    /// </summary>
    public void ShowDemo(string host)
    {
        _demoHost = host;
        _port = AppSettings.DefaultRemotePort;
        _key = RemoteKey.New();
        Error = "";
        IsRunning = true;
        Phones = 1;
        OnPropertyChanged(string.Empty);
    }

    public string PhonesText =>
        Phones switch
        {
            0 => Loc.T("remote.phones.none"),
            1 => Loc.T("remote.phones.one"),
            _ => Loc.F("remote.phones.many", Phones),
        };

    public string Key => _key;
    public string Hello => _hello;
    public string Snapshot => _snapshot;
    public byte[]? Preview => _preview;

    partial void OnIsRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(Url));
        OnPropertyChanged(nameof(Address));
    }

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    partial void OnPhonesChanged(int value)
    {
        OnPropertyChanged(nameof(PhonesText));
        OnPropertyChanged(nameof(HasPhones));
    }

    [RelayCommand]
    private void TurnOn() => IsOn = true;

    /// <summary>Makes a new key. Each phone must scan the new QR code.</summary>
    [RelayCommand]
    private void NewKey()
    {
        ActionTrail.Add("Remote: new key");
        _host.UpdateSettings(s => s with { RemoteKey = RemoteKey.New() });
    }

    /// <summary>Starts the server when the setting is on. Call it once after start.</summary>
    public void Apply()
    {
        if (_demoHost is not null)
        {
            return;
        }
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Port));
        var settings = _host.Settings;
        if (settings.RemoteOn && settings.RemoteKey.Length == 0)
        {
            // UpdateSettings calls Apply again.
            _host.UpdateSettings(s => s with { RemoteKey = RemoteKey.New() });
            return;
        }
        if (settings.RemoteKey != _key)
        {
            _key = settings.RemoteKey;
            _server?.DropAll();
            OnPropertyChanged(nameof(Url));
        }
        var port = settings.RemotePort is > 0 and < 65536
            ? settings.RemotePort
            : AppSettings.DefaultRemotePort;
        if (_server is not null && (!settings.RemoteOn || port != _port))
        {
            _ = StopAsync();
        }
        if (settings.RemoteOn && _server is null && !_starting)
        {
            _ = StartAsync(port);
        }
        if (!settings.RemoteOn)
        {
            Error = "";
        }
    }

    private async Task StartAsync(int port)
    {
        _starting = true;
        _port = port;
        var server = new RemoteServer(this);
        server.ClientsChanged += (_, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                Phones = server.ClientCount;
                SchedulePreview();
            });
        try
        {
            // LYRA_REMOTE_ADDRESS=127.0.0.1 keeps a dev run off the network (no firewall question).
            var address = IPAddress.TryParse(
                Environment.GetEnvironmentVariable("LYRA_REMOTE_ADDRESS"),
                out var local
            )
                ? local
                : IPAddress.Any;
            await server.StartAsync(address, port);
            _server = server;
            Error = "";
            IsRunning = true;
        }
        catch (Exception ex) when (ex is IOException or SocketException)
        {
            Log.Error("The remote server cannot start.", ex);
            Error = Loc.F("remote.error.port", port);
            await server.DisposeAsync();
        }
        finally
        {
            _starting = false;
        }
        // The setting changed while the server started.
        Apply();
    }

    private async Task StopAsync()
    {
        var server = _server;
        _server = null;
        IsRunning = false;
        Phones = 0;
        if (server is not null)
        {
            await server.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    /// <summary>Does a command of a phone, like a click in the live zone.</summary>
    public void Execute(RemoteCommand command) =>
        Dispatcher.UIThread.Post(() =>
        {
            ActionTrail.Add("Remote: " + command.Name);
            Run(command);
        });

    private void Run(RemoteCommand command)
    {
        var live = _live;
        switch (command.Name)
        {
            case "nextSong":
                live.NextSongCommand.Execute(null);
                break;
            case "previousSong":
                live.PreviousSongCommand.Execute(null);
                break;
            case "top":
                live.TopCommand.Execute(null);
                break;
            case "end":
                live.EndCommand.Execute(null);
                break;
            case "pageUp":
                live.PageUpCommand.Execute(null);
                break;
            case "pageDown":
                live.PageDownCommand.Execute(null);
                break;
            case RemoteCommand.Anchor:
                live.JumpToCommand.Execute(live.Anchors.ElementAtOrDefault(command.Index));
                break;
            case RemoteCommand.Slide:
                live.ShowSlideCommand.Execute(live.Slides.ElementAtOrDefault(command.Index));
                break;
            case "nextSlide":
                live.NextSlideCommand.Execute(null);
                break;
            case "previousSlide":
                live.PreviousSlideCommand.Execute(null);
                break;
            case "blank":
                live.ToggleBlankCommand.Execute(null);
                break;
            case "mode":
                live.ToggleModeCommand.Execute(null);
                break;
            case "controls":
                live.ToggleControlsCommand.Execute(null);
                break;
            case RemoteCommand.Theme:
                if (live.ThemeChoices.FirstOrDefault(c => c.Id == command.ThemeId) is { } choice)
                {
                    live.LiveTheme = choice;
                }
                break;
            case "resetTheme":
                live.ResetThemeCommand.Execute(null);
                break;
            case "here":
                live.ShowHereCommand.Execute(null);
                break;
            case "window":
                live.ShowWindowCommand.Execute(null);
                break;
            case "off":
                live.ShowNowhereCommand.Execute(null);
                break;
            case "stop":
                live.StopCommand.Execute(null);
                break;
        }
    }

    private void Watch<T>(System.Collections.ObjectModel.ObservableCollection<T> buttons)
        where T : PlaceButton
    {
        foreach (var button in buttons)
        {
            button.PropertyChanged += OnButtonChanged;
        }
        buttons.CollectionChanged += (_, e) =>
        {
            foreach (var button in e.NewItems?.OfType<T>() ?? [])
            {
                button.PropertyChanged += OnButtonChanged;
            }
            foreach (var button in e.OldItems?.OfType<T>() ?? [])
            {
                button.PropertyChanged -= OnButtonChanged;
            }
            ScheduleSnapshot();
        };
    }

    private void OnButtonChanged(object? sender, PropertyChangedEventArgs e) => ScheduleSnapshot();

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PresentationState.Offset)
            or nameof(PresentationState.TextOpacity)
            or nameof(PresentationState.Song)
            or nameof(PresentationState.Theme)
            or nameof(PresentationState.Mode)
            or nameof(PresentationState.SplashNumber)
            or nameof(PresentationState.SlideIndex)
            or nameof(PresentationState.Layout)
            or nameof(PresentationState.Aspect):
                SchedulePreview();
                break;
        }
        if (
            e.PropertyName
            is not (nameof(PresentationState.Offset) or nameof(PresentationState.TextOpacity))
        )
        {
            ScheduleSnapshot();
        }
    }

    // Many changes come together (a new song changes ten properties): send one state for all.
    private void ScheduleSnapshot()
    {
        if (_snapshotPending)
        {
            return;
        }
        _snapshotPending = true;
        Dispatcher.UIThread.Post(
            () =>
            {
                _snapshotPending = false;
                BuildSnapshot();
                _server?.Publish(_snapshot);
            },
            DispatcherPriority.Background
        );
    }

    // The first change draws at once. Then at most one picture for each pause, and one at the end.
    private void SchedulePreview()
    {
        if (Phones == 0)
        {
            _preview = null;
            return;
        }
        _previewDirty = true;
        if (!_previewTimer.IsEnabled)
        {
            _previewTimer.Start();
            Dispatcher.UIThread.Post(DrawPreview, DispatcherPriority.Background);
        }
    }

    private void OnPreviewTimer()
    {
        if (_previewDirty)
        {
            DrawPreview();
        }
        else
        {
            _previewTimer.Stop();
        }
    }

    private void DrawPreview()
    {
        _previewDirty = false;
        if (_server is null)
        {
            return;
        }
        try
        {
            var size = new Size(PreviewSize.Width, PreviewSize.Height);
            _canvas.Measure(size);
            _canvas.Arrange(new Rect(size));
            using var bitmap = new RenderTargetBitmap(PreviewSize);
            using (var context = bitmap.CreateDrawingContext())
            {
                _canvas.Render(context);
            }
            using var png = new MemoryStream();
            bitmap.Save(png, new PngBitmapEncoderOptions());
            _preview = png.ToArray();
            _server.PublishPreview(_preview);
        }
        catch (Exception ex)
        {
            // A preview error must never stop the presentation.
            Log.Error("The remote preview failed.", ex);
        }
    }

    private void BuildHello()
    {
        var texts = Loc
            .Instance.Keys("en")
            .Where(k =>
                k.StartsWith("live.", StringComparison.Ordinal)
                || k.StartsWith("remote.", StringComparison.Ordinal)
            )
            .ToDictionary(k => k, k => Loc.T(k));
        _hello = JsonSerializer.Serialize(
            new
            {
                type = "hello",
                lang = Loc.Instance.Language,
                texts,
            },
            Json
        );
    }

    private void BuildSnapshot()
    {
        var live = _live;
        var state = live.State;
        _snapshot = JsonSerializer.Serialize(
            new
            {
                type = "state",
                live = live.IsLive,
                title = live.Title,
                source = live.SourceLabel,
                since = live.ShownSince,
                previous = live.PreviousLabel,
                next = live.NextLabel,
                hasNeighbors = live.HasNeighbors,
                output = live.IsHere ? "here"
                : live.IsWindow ? "window"
                : "off",
                windowLabel = live.WindowLabel,
                slides = live.Slides.Select(s => new { label = s.Label, current = s.IsCurrent }),
                slidePosition = live.SlidePosition,
                anchors = live.Anchors.Select(a => new { name = a.Name, current = a.IsCurrent }),
                blank = state.IsBlank,
                dark = live.IsDarkMode,
                controlsOn = state.ControlsOn,
                themes = live.ThemeChoices.Select(t => new { id = t.Id, name = t.Name }),
                themeId = live.LiveTheme?.Id,
                themeOverride = live.HasThemeOverride,
            },
            Json
        );
    }

    /// <summary>
    /// The IPv4 address of this PC in the local network: of a running network card with a gateway,
    /// Wi-Fi or Ethernet first. "localhost" when there is none.
    /// </summary>
    private static string LocalAddress()
    {
        try
        {
            return NetworkInterface
                .GetAllNetworkInterfaces()
                .Where(n =>
                    n.OperationalStatus == OperationalStatus.Up
                    && n.NetworkInterfaceType
                        is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                )
                .Select(n => (Card: n, Props: n.GetIPProperties()))
                .Where(x => x.Props.GatewayAddresses.Any(g => !g.Address.Equals(IPAddress.Any)))
                .OrderBy(x =>
                    x.Card.NetworkInterfaceType
                        is NetworkInterfaceType.Wireless80211
                            or NetworkInterfaceType.Ethernet
                        ? 0
                        : 1
                )
                .SelectMany(x => x.Props.UnicastAddresses)
                .Select(a => a.Address)
                .FirstOrDefault(a =>
                    a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)
                )
                ?.ToString()
                ?? "localhost";
        }
        catch (NetworkInformationException)
        {
            return "localhost";
        }
    }
}
