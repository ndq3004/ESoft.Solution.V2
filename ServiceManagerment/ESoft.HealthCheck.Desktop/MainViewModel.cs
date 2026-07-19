using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Desktop;

public sealed partial class ServiceRowViewModel : ObservableObject
{
    public required ServiceDefinition Service { get; init; }
    [ObservableProperty] private HealthCheckResult _health = HealthCheckResult.Unknown(string.Empty);
    [ObservableProperty] private ProcessSnapshot _process = new(string.Empty, ProcessState.NotRunning, null, null);
    public int SuccessfulChecks { get; set; }
    public int CompletedChecks { get; set; }
    public double Uptime => CompletedChecks == 0 ? 0 : SuccessfulChecks * 100d / CompletedChecks;
    public void NotifyUptimeChanged() => OnPropertyChanged(nameof(Uptime));
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IConfigurationService _configurationService;
    private readonly HealthRefreshCoordinator _refreshCoordinator;
    private readonly IServiceProcessManager _processManager;
    private readonly ISwaggerDocumentService _swaggerService;
    private CancellationTokenSource? _autoRefresh;

    [ObservableProperty] private AppConfiguration? _configuration;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "Loading configuration...";
    [ObservableProperty] private DateTimeOffset? _lastUpdated;
    [ObservableProperty] private ServiceRowViewModel? _selectedService;
    [ObservableProperty] private SwaggerDocument? _selectedSwagger;

    public MainViewModel(IConfigurationService configurationService, HealthRefreshCoordinator refreshCoordinator, IServiceProcessManager processManager, ISwaggerDocumentService swaggerService)
    {
        _configurationService = configurationService;
        _refreshCoordinator = refreshCoordinator;
        _processManager = processManager;
        _swaggerService = swaggerService;
        _processManager.StateChanged += (_, snapshot) =>
        {
            var row = Services.FirstOrDefault(x => x.Service.Id == snapshot.ServiceId);
            if (row is not null) row.Process = snapshot;
        };
    }

    public ObservableCollection<ServiceRowViewModel> Services { get; } = [];
    public IServiceProcessManager ProcessManager => _processManager;
    public IReadOnlyList<string> EnvironmentNames => Configuration?.Environments.Select(x => x.Name).ToArray() ?? [];

    public async Task InitializeAsync()
    {
        try
        {
            Configuration = await _configurationService.LoadAsync();
            LoadActiveProfile();
            StatusMessage = $"Configuration: {_configurationService.ConfigurationPath}";
            await RefreshAsync();
            StartAutoRefresh();
        }
        catch (Exception exception) { StatusMessage = $"Configuration error: {exception.Message}"; }
    }

    public async Task RefreshAsync()
    {
        if (Configuration is null || IsBusy) return;
        IsBusy = true;
        StatusMessage = "Checking enabled services...";
        try
        {
            var results = await _refreshCoordinator.RefreshAsync(Services.Select(x => x.Service), Configuration.GlobalSettings, CancellationToken.None);
            foreach (var result in results)
            {
                var row = Services.First(x => x.Service.Id == result.ServiceId);
                row.Health = result;
                row.CompletedChecks++;
                if (result.Status is HealthState.Healthy or HealthState.Degraded) row.SuccessfulChecks++;
                row.NotifyUptimeChanged();
            }
            LastUpdated = DateTimeOffset.Now;
            StatusMessage = $"Updated {results.Count} services.";
        }
        catch (Exception exception) when (exception is not OperationCanceledException) { StatusMessage = exception.Message; }
        finally { IsBusy = false; }
    }

    public async Task ChangeEnvironmentAsync(string environment)
    {
        if (Configuration is null || Configuration.ActiveEnvironment == environment) return;
        Configuration.ActiveEnvironment = environment;
        await _configurationService.SaveAsync(Configuration);
        _swaggerService.Invalidate();
        LoadActiveProfile();
        await RefreshAsync();
    }

    public async Task SaveConfigurationAsync()
    {
        if (Configuration is null) return;
        var errors = ConfigurationValidator.Validate(Configuration);
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        await _configurationService.SaveAsync(Configuration);
        _swaggerService.Invalidate();
        LoadActiveProfile();
        StatusMessage = "Configuration saved.";
        StartAutoRefresh();
    }

    public async Task StartSelectedAsync()
    {
        if (SelectedService is null || Configuration is null) return;
        IsBusy = true;
        try { SelectedService.Process = await _processManager.StartAsync(SelectedService.Service, Configuration.GlobalSettings, CancellationToken.None); }
        finally { IsBusy = false; }
    }

    public async Task StopSelectedAsync()
    {
        if (SelectedService is null || Configuration is null) return;
        IsBusy = true;
        try { SelectedService.Process = await _processManager.StopAsync(SelectedService.Service.Id, TimeSpan.FromSeconds(Configuration.GlobalSettings.ShutdownTimeoutSeconds), CancellationToken.None); }
        finally { IsBusy = false; }
    }

    public async Task LoadSwaggerAsync(bool forceRefresh = false)
    {
        if (SelectedService is null || Configuration is null) return;
        IsBusy = true;
        try
        {
            SelectedSwagger = await _swaggerService.LoadAsync(SelectedService.Service, Configuration.GlobalSettings, forceRefresh, CancellationToken.None);
            StatusMessage = $"Loaded {SelectedSwagger.Endpoints.Count} endpoints.";
        }
        catch (Exception exception) { SelectedSwagger = null; StatusMessage = $"Swagger unavailable: {exception.Message}"; }
        finally { IsBusy = false; }
    }

    private void LoadActiveProfile()
    {
        Services.Clear();
        if (Configuration is null) return;
        foreach (var service in Configuration.ActiveProfile.Services.OrderBy(x => x.SortOrder))
            Services.Add(new ServiceRowViewModel { Service = service, Health = HealthCheckResult.Unknown(service.Id), Process = _processManager.GetSnapshot(service.Id) });
        SelectedService = Services.FirstOrDefault();
        OnPropertyChanged(nameof(EnvironmentNames));
    }

    private void StartAutoRefresh()
    {
        _autoRefresh?.Cancel();
        if (Configuration is null || Configuration.GlobalSettings.RefreshIntervalSeconds <= 0) return;
        _autoRefresh = new CancellationTokenSource();
        _ = RunAutoRefreshAsync(_autoRefresh.Token);
    }

    private async Task RunAutoRefreshAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(Configuration!.GlobalSettings.RefreshIntervalSeconds), token);
            await RefreshAsync();
        }
    }
}
