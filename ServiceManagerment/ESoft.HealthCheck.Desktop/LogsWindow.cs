using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Desktop;

public sealed class LogsWindow : Window
{
    private readonly IServiceProcessManager _processManager;
    private readonly IReadOnlyDictionary<string, string> _serviceNames;
    private readonly ObservableCollection<ProcessLogEntry> _visibleEntries = [];
    private readonly ListBox _list = new();
    private readonly ComboBox _serviceFilter = new();

    public LogsWindow(IServiceProcessManager processManager, IReadOnlyList<ServiceDefinition> services)
    {
        _processManager = processManager;
        _serviceNames = services.ToDictionary(x => x.Id, x => x.DisplayLabel, StringComparer.OrdinalIgnoreCase);
        Title = "Process Logs";
        Width = 1050;
        Height = 680;
        MinWidth = 760;
        MinHeight = 480;
        Background = Brush.Parse("#0B1120");
        Content = BuildLayout();
        _processManager.LogReceived += OnLogReceived;
        Closed += (_, _) => _processManager.LogReceived -= OnLogReceived;
        ReloadEntries();
    }

    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(22) };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        header.Children.Add(new StackPanel
        {
            Children =
            {
                new TextBlock { Text = "Process Logs", FontSize = 26, FontWeight = FontWeight.Bold },
                new TextBlock { Text = "Start/Stop lifecycle events and child-process output", Foreground = Brush.Parse("#94A3B8") }
            }
        });
        _serviceFilter.Width = 190;
        _serviceFilter.Margin = new Thickness(8);
        _serviceFilter.ItemsSource = new[] { "All services" }.Concat(_serviceNames.Values.Order()).ToArray();
        _serviceFilter.SelectedIndex = 0;
        _serviceFilter.SelectionChanged += (_, _) => ReloadEntries();
        Grid.SetColumn(_serviceFilter, 1);
        header.Children.Add(_serviceFilter);
        var clearView = new Button { Content = "Refresh view", Margin = new Thickness(8) };
        clearView.Click += (_, _) => ReloadEntries();
        Grid.SetColumn(clearView, 2);
        header.Children.Add(clearView);
        root.Children.Add(header);

        _list.ItemsSource = _visibleEntries;
        _list.Margin = new Thickness(0, 18, 0, 12);
        _list.ItemTemplate = new FuncDataTemplate<ProcessLogEntry>((entry, _) => CreateLogRow(entry!));
        Grid.SetRow(_list, 1);
        root.Children.Add(_list);

        var note = new TextBlock
        {
            Text = "The view keeps the latest 2,000 entries for the current application session. Standard error is shown in red.",
            Foreground = Brush.Parse("#64748B")
        };
        Grid.SetRow(note, 2);
        root.Children.Add(note);
        return root;
    }

    private Control CreateLogRow(ProcessLogEntry entry)
    {
        var service = _serviceNames.GetValueOrDefault(entry.ServiceId, entry.ServiceId);
        var color = entry.Level switch
        {
            ProcessLogLevel.Error => "#F87171",
            ProcessLogLevel.Warning => "#FBBF24",
            _ when entry.Source == ProcessLogSource.StandardOutput => "#A7F3D0",
            _ => "#CBD5E1"
        };
        return new TextBlock
        {
            Text = $"{entry.Timestamp:HH:mm:ss.fff}  [{service}] [{entry.Source}] {entry.Message}",
            FontFamily = new FontFamily("Consolas"),
            Foreground = Brush.Parse(color),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8, 3)
        };
    }

    private void OnLogReceived(object? sender, ProcessLogEntry entry)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!MatchesFilter(entry)) return;
            _visibleEntries.Add(entry);
            while (_visibleEntries.Count > 2_000) _visibleEntries.RemoveAt(0);
            _list.ScrollIntoView(entry);
        });
    }

    private void ReloadEntries()
    {
        _visibleEntries.Clear();
        foreach (var entry in _processManager.GetLogs().Where(MatchesFilter)) _visibleEntries.Add(entry);
        if (_visibleEntries.Count > 0) _list.ScrollIntoView(_visibleEntries[^1]);
    }

    private bool MatchesFilter(ProcessLogEntry entry)
    {
        var selected = _serviceFilter.SelectedItem as string;
        return string.IsNullOrWhiteSpace(selected) || selected == "All services" ||
               string.Equals(_serviceNames.GetValueOrDefault(entry.ServiceId, entry.ServiceId), selected, StringComparison.OrdinalIgnoreCase);
    }
}
