using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Infrastructure;

namespace ESoft.HealthCheck.Desktop;

public sealed class App : Avalonia.Application
{
    private ServiceProcessManager? _processManager;

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var httpClient = new HttpClient { DefaultRequestHeaders = { { "User-Agent", "ESoft-HealthCheck/1.0" } } };
            var configuration = new JsonConfigurationService();
            var health = new HttpHealthCheckService(httpClient);
            var swagger = new SwaggerDocumentService(httpClient);
            _processManager = new ServiceProcessManager();
            var viewModel = new MainViewModel(configuration, new HealthRefreshCoordinator(health), _processManager, swagger);
            desktop.MainWindow = new MainWindow(viewModel);
            desktop.ShutdownRequested += OnShutdownRequested;
        }
        base.OnFrameworkInitializationCompleted();
    }

    private async void OnShutdownRequested(object? sender, ShutdownRequestedEventArgs e)
    {
        if (_processManager is null) return;
        e.Cancel = true;
        try { await _processManager.StopAllAsync(TimeSpan.FromSeconds(10), CancellationToken.None); }
        finally
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.ShutdownRequested -= OnShutdownRequested;
                desktop.Shutdown();
            }
        }
    }
}

