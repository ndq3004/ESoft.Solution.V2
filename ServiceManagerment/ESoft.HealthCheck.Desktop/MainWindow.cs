using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Desktop;

public sealed partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = null!;
    private TextBlock NamedText(string name) => this.FindControl<TextBlock>(name)!;

    public MainWindow() => AvaloniaXamlLoader.Load(this);

    public MainWindow(MainViewModel viewModel) : this()
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        Opened += OnOpened;
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(MainViewModel.SelectedService) or nameof(MainViewModel.SelectedSwagger))
                Dispatcher.UIThread.Post(RefreshDetails);
        };
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        await _viewModel.InitializeAsync();
        RefreshSummary(); RefreshDetails(); SubscribeRows();
    }

    private void OnServiceSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: ServiceRowViewModel row }) _viewModel.SelectedService = row;
    }

    private async void OnEnvironmentSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { SelectedItem: string name }) await _viewModel.ChangeEnvironmentAsync(name);
    }

    private async void OnRefresh(object? sender, RoutedEventArgs e)
    {
        await _viewModel.RefreshAsync(); RefreshSummary(); RefreshDetails(); SubscribeRows();
    }

    private async void OnSettings(object? sender, RoutedEventArgs e)
    {
        await new SettingsWindow(_viewModel).ShowDialog(this); SubscribeRows(); RefreshSummary();
    }

    private void OnLogs(object? sender, RoutedEventArgs e) =>
        new LogsWindow(_viewModel.ProcessManager, _viewModel.Services.Select(x => x.Service).ToArray()).Show(this);

    private async void OnStart(object? sender, RoutedEventArgs e) { await _viewModel.StartSelectedAsync(); RefreshDetails(); }
    private async void OnStop(object? sender, RoutedEventArgs e) { await _viewModel.StopSelectedAsync(); RefreshDetails(); }
    private async void OnLoadSwagger(object? sender, RoutedEventArgs e) { await _viewModel.LoadSwaggerAsync(); RefreshDetails(); }

    private void RefreshSummary()
    {
        NamedText("HealthyCount").Text = _viewModel.Services.Count(x => x.Health.Status == HealthState.Healthy).ToString();
        NamedText("DegradedCount").Text = _viewModel.Services.Count(x => x.Health.Status == HealthState.Degraded).ToString();
        NamedText("UnhealthyCount").Text = _viewModel.Services.Count(x => x.Health.Status == HealthState.Unhealthy).ToString();
        NamedText("TotalCount").Text = _viewModel.Services.Count.ToString();
        var completed = _viewModel.Services.Where(x => x.Health.CheckedAt != DateTimeOffset.MinValue).ToArray();
        NamedText("AverageResponse").Text = completed.Length == 0 ? "0 ms" : $"{completed.Average(x => x.Health.ResponseTimeMs):F0} ms";
    }

    private void RefreshDetails()
    {
        var row = _viewModel.SelectedService;
        NamedText("DetailsTitle").Text = row?.Service.DisplayLabel ?? "Select a service";
        NamedText("DetailsContent").Text = row is null ? "Choose a service to inspect it." :
            $"{row.Service.BaseUrl}\nHealth: {row.Health.Status} ({row.Health.ResponseTimeMs} ms)\nProcess: {row.Process.State}\nLast check: {(row.Health.CheckedAt == DateTimeOffset.MinValue ? "Never" : row.Health.CheckedAt.ToString("g"))}\nSession uptime: {row.Uptime:F1}%\n{row.Health.ErrorMessage}";
        SwaggerPanel.Children.Clear();
        if (_viewModel.SelectedSwagger is null)
        {
            SwaggerPanel.Children.Add(new TextBlock { Text = "Swagger documentation has not been loaded.", Foreground = Avalonia.Media.Brush.Parse("#94A3B8") });
            return;
        }
        foreach (var endpoint in _viewModel.SelectedSwagger.Endpoints.Take(200))
            SwaggerPanel.Children.Add(new TextBlock { Text = $"{endpoint.Method,-7} {endpoint.Route}  {endpoint.Summary}", TextWrapping = Avalonia.Media.TextWrapping.Wrap });
    }

    private void SubscribeRows()
    {
        foreach (var row in _viewModel.Services)
            row.PropertyChanged += (_, _) => Dispatcher.UIThread.Post(() => { RefreshSummary(); if (row == _viewModel.SelectedService) RefreshDetails(); });
    }
}
