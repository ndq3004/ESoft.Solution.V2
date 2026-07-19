using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Desktop;

public sealed class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly TextBlock _healthyCount = Metric("0");
    private readonly TextBlock _degradedCount = Metric("0");
    private readonly TextBlock _unhealthyCount = Metric("0");
    private readonly TextBlock _totalCount = Metric("0");
    private readonly TextBlock _averageResponse = Metric("0 ms");
    private readonly TextBlock _detailsTitle = new() { FontSize = 24, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _detailsContent = new() { TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _swaggerPanel = new() { Spacing = 6 };

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        Title = "E-Soft Health Check";
        Width = 1440;
        Height = 900;
        MinWidth = 1200;
        MinHeight = 720;
        Background = Brush.Parse("#0B1120");
        Content = BuildLayout();
        Opened += async (_, _) =>
        {
            await _viewModel.InitializeAsync();
            RefreshSummary();
            RefreshDetails();
            SubscribeRows();
        };
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(MainViewModel.SelectedService) or nameof(MainViewModel.SelectedSwagger))
                Dispatcher.UIThread.Post(RefreshDetails);
        };
    }

    private Control BuildLayout()
    {
        var shell = new Grid { ColumnDefinitions = new ColumnDefinitions("220,*") };
        shell.Children.Add(BuildSidebar());
        var content = BuildContent();
        Grid.SetColumn(content, 1);
        shell.Children.Add(content);
        return shell;
    }

    private Control BuildSidebar()
    {
        var panel = new DockPanel { Background = Brush.Parse("#111827"), Margin = new Thickness(0, 0, 1, 0) };
        var title = new StackPanel { Margin = new Thickness(20, 24), Spacing = 3 };
        title.Children.Add(new TextBlock { Text = "E-SOFT", Foreground = Brush.Parse("#60A5FA"), FontWeight = FontWeight.Bold, FontSize = 18 });
        title.Children.Add(new TextBlock { Text = "Health Check", Foreground = Brushes.White, FontSize = 22, FontWeight = FontWeight.SemiBold });
        DockPanel.SetDock(title, Dock.Top);
        panel.Children.Add(title);

        var footer = new StackPanel { Margin = new Thickness(14, 12), Spacing = 8 };
        var settings = new Button { Content = "Settings", HorizontalContentAlignment = HorizontalAlignment.Left };
        settings.Click += async (_, _) =>
        {
            var window = new SettingsWindow(_viewModel);
            await window.ShowDialog(this);
            SubscribeRows();
            RefreshSummary();
        };
        var utilityRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        utilityRow.Children.Add(settings);
        var logs = new Button { Content = "Logs", HorizontalContentAlignment = HorizontalAlignment.Left };
        logs.Click += (_, _) => new LogsWindow(_viewModel.ProcessManager, _viewModel.Services.Select(x => x.Service).ToArray()).Show(this);
        utilityRow.Children.Add(logs);
        footer.Children.Add(utilityRow);
        footer.Children.Add(new Button { Content = "About", HorizontalContentAlignment = HorizontalAlignment.Left });
        DockPanel.SetDock(footer, Dock.Bottom);
        panel.Children.Add(footer);

        var navigation = new ListBox
        {
            Margin = new Thickness(10),
            ItemsSource = _viewModel.Services,
            ItemTemplate = new FuncDataTemplate<ServiceRowViewModel>((row, _) => new TextBlock
            {
                Text = row?.Service.DisplayLabel ?? string.Empty,
                Margin = new Thickness(8, 7),
                TextTrimming = TextTrimming.CharacterEllipsis
            })
        };
        navigation.SelectionChanged += (_, _) =>
        {
            if (navigation.SelectedItem is ServiceRowViewModel row) _viewModel.SelectedService = row;
        };
        panel.Children.Add(navigation);
        return panel;
    }

    private Control BuildContent()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"), Margin = new Thickness(28, 22) };
        var toolbar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        toolbar.Children.Add(new StackPanel
        {
            Children =
            {
                new TextBlock { Text = "Service Overview", FontSize = 28, FontWeight = FontWeight.Bold },
                new TextBlock { Text = "Live health, process ownership, and API documentation", Foreground = Brush.Parse("#94A3B8") }
            }
        });
        var environment = new ComboBox { Width = 170, Margin = new Thickness(8), PlaceholderText = "Environment" };
        environment.Bind(ItemsControl.ItemsSourceProperty, new Binding(nameof(MainViewModel.EnvironmentNames)));
        environment.SelectionChanged += async (_, _) =>
        {
            if (environment.SelectedItem is string name) await _viewModel.ChangeEnvironmentAsync(name);
        };
        Grid.SetColumn(environment, 1);
        toolbar.Children.Add(environment);
        var refresh = new Button { Content = "Refresh", Margin = new Thickness(8), Padding = new Thickness(18, 9) };
        refresh.Click += async (_, _) => { await _viewModel.RefreshAsync(); RefreshSummary(); RefreshDetails(); SubscribeRows(); };
        Grid.SetColumn(refresh, 2);
        toolbar.Children.Add(refresh);
        root.Children.Add(toolbar);

        var cards = new UniformGrid { Columns = 5, Margin = new Thickness(0, 24, 0, 20) };
        cards.Children.Add(Card("Healthy", _healthyCount, "#22C55E"));
        cards.Children.Add(Card("Degraded", _degradedCount, "#F59E0B"));
        cards.Children.Add(Card("Unhealthy", _unhealthyCount, "#EF4444"));
        cards.Children.Add(Card("Total services", _totalCount, "#60A5FA"));
        cards.Children.Add(Card("Average response", _averageResponse, "#A78BFA"));
        Grid.SetRow(cards, 1);
        root.Children.Add(cards);

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,2*"), ColumnSpacing = 18 };
        body.Children.Add(BuildServiceTable());
        var details = BuildDetails();
        Grid.SetColumn(details, 1);
        body.Children.Add(details);
        Grid.SetRow(body, 2);
        root.Children.Add(body);

        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 16, 0, 0) };
        var status = new TextBlock { Foreground = Brush.Parse("#94A3B8") };
        status.Bind(TextBlock.TextProperty, new Binding(nameof(MainViewModel.StatusMessage)));
        footer.Children.Add(status);
        var updated = new TextBlock { Foreground = Brush.Parse("#94A3B8") };
        updated.Bind(TextBlock.TextProperty, new Binding(nameof(MainViewModel.LastUpdated)) { StringFormat = "Last updated: {0:g}" });
        Grid.SetColumn(updated, 1);
        footer.Children.Add(updated);
        Grid.SetRow(footer, 3);
        root.Children.Add(footer);
        return root;
    }

    private Control BuildServiceTable()
    {
        var panel = new DockPanel();
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,*,*,*,*"), Margin = new Thickness(14, 10) };
        AddCell(header, "SERVICE", 0); AddCell(header, "HEALTH", 1); AddCell(header, "PROCESS", 2); AddCell(header, "RESPONSE", 3); AddCell(header, "UPTIME", 4);
        DockPanel.SetDock(header, Dock.Top);
        panel.Children.Add(header);
        var list = new ListBox
        {
            ItemsSource = _viewModel.Services,
            ItemTemplate = new FuncDataTemplate<ServiceRowViewModel>((row, _) => CreateTableRow(row!))
        };
        list.SelectionChanged += (_, _) => { if (list.SelectedItem is ServiceRowViewModel row) _viewModel.SelectedService = row; };
        panel.Children.Add(list);
        return new Border { Background = Brush.Parse("#111827"), CornerRadius = new CornerRadius(12), Child = panel };
    }

    private Control BuildDetails()
    {
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 14 };
        panel.Children.Add(_detailsTitle);
        panel.Children.Add(_detailsContent);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var start = new Button { Content = "Start" }; start.Click += async (_, _) => { await _viewModel.StartSelectedAsync(); RefreshDetails(); };
        var stop = new Button { Content = "Stop" }; stop.Click += async (_, _) => { await _viewModel.StopSelectedAsync(); RefreshDetails(); };
        var swagger = new Button { Content = "Load Swagger" }; swagger.Click += async (_, _) => { await _viewModel.LoadSwaggerAsync(); RefreshDetails(); };
        actions.Children.Add(start); actions.Children.Add(stop); actions.Children.Add(swagger);
        panel.Children.Add(actions);
        panel.Children.Add(new Separator());
        panel.Children.Add(new TextBlock { Text = "OpenAPI endpoints", FontSize = 17, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(new ScrollViewer { Content = _swaggerPanel, MaxHeight = 420 });
        return new Border { Background = Brush.Parse("#111827"), CornerRadius = new CornerRadius(12), Child = panel };
    }

    private static Control CreateTableRow(ServiceRowViewModel row)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,*,*,*,*"), Margin = new Thickness(14, 10) };
        var name = new TextBlock { Text = row.Service.DisplayLabel, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        grid.Children.Add(name);
        var health = new TextBlock(); health.Bind(TextBlock.TextProperty, new Binding("Health.Status")); Grid.SetColumn(health, 1); grid.Children.Add(health);
        var process = new TextBlock(); process.Bind(TextBlock.TextProperty, new Binding("Process.State")); Grid.SetColumn(process, 2); grid.Children.Add(process);
        var response = new TextBlock(); response.Bind(TextBlock.TextProperty, new Binding("Health.ResponseTimeMs") { StringFormat = "{0} ms" }); Grid.SetColumn(response, 3); grid.Children.Add(response);
        var uptime = new TextBlock(); uptime.Bind(TextBlock.TextProperty, new Binding(nameof(ServiceRowViewModel.Uptime)) { StringFormat = "{0:F1}%" }); Grid.SetColumn(uptime, 4); grid.Children.Add(uptime);
        return grid;
    }

    private void RefreshSummary()
    {
        _healthyCount.Text = _viewModel.Services.Count(x => x.Health.Status == HealthState.Healthy).ToString();
        _degradedCount.Text = _viewModel.Services.Count(x => x.Health.Status == HealthState.Degraded).ToString();
        _unhealthyCount.Text = _viewModel.Services.Count(x => x.Health.Status == HealthState.Unhealthy).ToString();
        _totalCount.Text = _viewModel.Services.Count.ToString();
        var completed = _viewModel.Services.Where(x => x.Health.CheckedAt != DateTimeOffset.MinValue).ToArray();
        _averageResponse.Text = completed.Length == 0 ? "0 ms" : $"{completed.Average(x => x.Health.ResponseTimeMs):F0} ms";
    }

    private void RefreshDetails()
    {
        var row = _viewModel.SelectedService;
        _detailsTitle.Text = row?.Service.DisplayLabel ?? "Select a service";
        _detailsContent.Text = row is null ? "Choose a service to inspect it." :
            $"{row.Service.BaseUrl}\nHealth: {row.Health.Status} ({row.Health.ResponseTimeMs} ms)\nProcess: {row.Process.State}\nLast check: {(row.Health.CheckedAt == DateTimeOffset.MinValue ? "Never" : row.Health.CheckedAt.ToString("g"))}\nSession uptime: {row.Uptime:F1}%\n{row.Health.ErrorMessage}";
        _swaggerPanel.Children.Clear();
        if (_viewModel.SelectedSwagger is null)
        {
            _swaggerPanel.Children.Add(new TextBlock { Text = "Swagger documentation has not been loaded.", Foreground = Brush.Parse("#94A3B8") });
            return;
        }
        foreach (var endpoint in _viewModel.SelectedSwagger.Endpoints.Take(200))
            _swaggerPanel.Children.Add(new TextBlock { Text = $"{endpoint.Method,-7} {endpoint.Route}  {endpoint.Summary}", TextWrapping = TextWrapping.Wrap });
    }

    private void SubscribeRows()
    {
        foreach (var row in _viewModel.Services)
            row.PropertyChanged += (_, _) => Dispatcher.UIThread.Post(() => { RefreshSummary(); if (row == _viewModel.SelectedService) RefreshDetails(); });
    }

    private static Border Card(string title, TextBlock value, string accent)
    {
        var panel = new StackPanel { Margin = new Thickness(18), Spacing = 6 };
        panel.Children.Add(new TextBlock { Text = title, Foreground = Brush.Parse("#94A3B8") });
        value.Foreground = Brush.Parse(accent);
        panel.Children.Add(value);
        return new Border { Background = Brush.Parse("#111827"), CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 12, 0), Child = panel };
    }

    private static TextBlock Metric(string text) => new() { Text = text, FontSize = 27, FontWeight = FontWeight.Bold };
    private static void AddCell(Grid grid, string text, int column) { var cell = new TextBlock { Text = text, Foreground = Brush.Parse("#64748B"), FontSize = 11 }; Grid.SetColumn(cell, column); grid.Children.Add(cell); }
}
