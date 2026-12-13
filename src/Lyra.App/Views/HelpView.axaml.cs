using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Lyra.App.Controls;
using Lyra.App.ViewModels;
using Lyra.Core.Help;

namespace Lyra.App.Views;

/// <summary>The help: a list of topics at the left, the open topic at the right.</summary>
public partial class HelpView : UserControl
{
    private HelpViewModel? _vm;

    public HelpView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null)
        {
            _vm.PropertyChanged -= OnVmChanged;
        }
        _vm = DataContext as HelpViewModel;
        if (_vm is not null)
        {
            _vm.PropertyChanged += OnVmChanged;
        }
        Render();
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HelpViewModel.Selected))
        {
            Render();
        }
    }

    private void Render()
    {
        Body.Children.Clear();
        Article.Offset = default;
        if (_vm?.Selected is not { } topic)
        {
            return;
        }
        Body.Children.Add(
            new TextBlock
            {
                Classes = { "h1" },
                Text = topic.Title,
                Margin = new Thickness(0, 0, 0, 16),
            }
        );
        foreach (var block in topic.Blocks)
        {
            Body.Children.Add(Make(block));
        }
    }

    private Control Make(HelpBlock block) =>
        block.Kind switch
        {
            HelpBlockKind.Heading => new TextBlock { Classes = { "h3" }, Text = block.Text },
            HelpBlockKind.Bullet => Bullet(block.Text),
            HelpBlockKind.Keys => KeyRow(block),
            HelpBlockKind.Code => new Border
            {
                Classes = { "code" },
                Child = new TextBlock { Text = block.Text },
            },
            HelpBlockKind.Link => new HyperlinkButton
            {
                Content = "↗ " + block.Text,
                NavigateUri = new Uri(block.Target),
            },
            HelpBlockKind.TopicLink => TopicLink(block),
            _ => new TextBlock { Classes = { "para" }, Text = block.Text },
        };

    private static Grid Bullet(string text)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("18,*") };
        grid.Children.Add(new TextBlock { Classes = { "dot" }, Text = "•" });
        var body = new TextBlock
        {
            Classes = { "para" },
            Text = text,
            Margin = new Thickness(0, 0, 0, 4),
        };
        Grid.SetColumn(body, 1);
        grid.Children.Add(body);
        return grid;
    }

    private static Grid KeyRow(HelpBlock block)
    {
        var grid = new Grid
        {
            Classes = { "keyRow" },
            ColumnDefinitions = new ColumnDefinitions("220,*"),
        };
        grid.Children.Add(
            new KeyCaps { Keys = block.Keys, HorizontalAlignment = HorizontalAlignment.Left }
        );
        var text = new TextBlock
        {
            Text = block.Text,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
        };
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        return grid;
    }

    private HyperlinkButton TopicLink(HelpBlock block)
    {
        var link = new HyperlinkButton { Content = "→ " + block.Text };
        link.Click += (_, _) => _vm?.Open(block.Target);
        return link;
    }
}
