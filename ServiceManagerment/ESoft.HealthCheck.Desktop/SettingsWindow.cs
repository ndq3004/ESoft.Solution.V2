using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Desktop;

public sealed class SettingsWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ListBox _services = new();
    private readonly TextBox _name = new() { PlaceholderText = "Name" };
    private readonly TextBox _displayName = new() { PlaceholderText = "Display name" };
    private readonly TextBox _baseUrl = new() { PlaceholderText = "Base URL" };
    private readonly TextBox _workingDirectory = new() { PlaceholderText = "Working directory (optional)" };
    private readonly TextBox _executable = new() { PlaceholderText = "Executable (optional)" };
    private readonly TextBox _arguments = new() { PlaceholderText = "Arguments, one per line", AcceptsReturn = true, Height = 90 };
    private readonly TextBox _healthPath = new();
    private readonly TextBox _swaggerPath = new();
    private readonly NumericUpDown _timeout = new() { Minimum = 1, Maximum = 300 };
    private readonly NumericUpDown _refresh = new() { Minimum = 0, Maximum = 3600 };
    private readonly TextBlock _message = new();

    public SettingsWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        Title = "Settings";
        Width = 900;
        Height = 680;
        MinWidth = 760;
        MinHeight = 560;
        Content = Build();
        LoadConfiguration();
    }

    private Control Build()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(22) };
        root.Children.Add(new TextBlock { Text = "Configuration", FontSize = 26, FontWeight = Avalonia.Media.FontWeight.Bold });
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("1*,2*"), ColumnSpacing = 20, Margin = new Thickness(0, 20) };
        Grid.SetRow(body, 1);
        root.Children.Add(body);

        var left = new DockPanel();
        var serviceActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8) };
        var add = new Button { Content = "Add" }; add.Click += (_, _) => AddService();
        var delete = new Button { Content = "Delete" }; delete.Click += (_, _) => DeleteService();
        serviceActions.Children.Add(add); serviceActions.Children.Add(delete);
        DockPanel.SetDock(serviceActions, Dock.Bottom);
        left.Children.Add(serviceActions);
        _services.SelectionChanged += (_, _) => LoadSelectedService();
        left.Children.Add(_services);
        body.Children.Add(left);

        var form = new StackPanel { Spacing = 9 };
        form.Children.Add(new TextBlock { Text = "Global", FontSize = 17, FontWeight = Avalonia.Media.FontWeight.SemiBold });
        form.Children.Add(Label("Health path", _healthPath));
        form.Children.Add(Label("Swagger path", _swaggerPath));
        form.Children.Add(Label("Request timeout (seconds)", _timeout));
        form.Children.Add(Label("Refresh interval (seconds, 0 = off)", _refresh));
        form.Children.Add(new Separator { Margin = new Thickness(0, 8) });
        form.Children.Add(new TextBlock { Text = "Selected service", FontSize = 17, FontWeight = Avalonia.Media.FontWeight.SemiBold });
        form.Children.Add(_name); form.Children.Add(_displayName); form.Children.Add(_baseUrl);
        form.Children.Add(_workingDirectory); form.Children.Add(_executable); form.Children.Add(_arguments);
        var apply = new Button { Content = "Apply selected service", HorizontalAlignment = HorizontalAlignment.Left };
        apply.Click += (_, _) => ApplySelectedService();
        form.Children.Add(apply);
        Grid.SetColumn(form, 1);
        body.Children.Add(new ScrollViewer { Content = form });
        Grid.SetColumn(body.Children[^1], 1);

        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        footer.Children.Add(_message);
        var cancel = new Button { Content = "Cancel", Margin = new Thickness(6) }; cancel.Click += (_, _) => Close();
        Grid.SetColumn(cancel, 1); footer.Children.Add(cancel);
        var save = new Button { Content = "Save", Margin = new Thickness(6) }; save.Click += async (_, _) => await SaveAsync();
        Grid.SetColumn(save, 2); footer.Children.Add(save);
        Grid.SetRow(footer, 2); root.Children.Add(footer);
        return root;
    }

    private void LoadConfiguration()
    {
        var config = _viewModel.Configuration!;
        _healthPath.Text = config.GlobalSettings.HealthPath;
        _swaggerPath.Text = config.GlobalSettings.SwaggerPath;
        _timeout.Value = config.GlobalSettings.RequestTimeoutSeconds;
        _refresh.Value = config.GlobalSettings.RefreshIntervalSeconds;
        RefreshServices();
    }

    private void RefreshServices()
    {
        _services.ItemsSource = null;
        _services.ItemsSource = _viewModel.Configuration!.ActiveProfile.Services;
        _services.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<ServiceDefinition>((x, _) => new TextBlock { Text = x?.DisplayLabel ?? string.Empty, Margin = new Thickness(6) });
        _services.SelectedIndex = _viewModel.Configuration.ActiveProfile.Services.Count > 0 ? 0 : -1;
    }

    private void LoadSelectedService()
    {
        if (_services.SelectedItem is not ServiceDefinition service) return;
        _name.Text = service.Name; _displayName.Text = service.DisplayName; _baseUrl.Text = service.BaseUrl;
        _workingDirectory.Text = service.WorkingDirectory; _executable.Text = service.Executable;
        _arguments.Text = string.Join(Environment.NewLine, service.Arguments);
    }

    private void ApplySelectedService()
    {
        if (_services.SelectedItem is not ServiceDefinition service) return;
        service.Name = _name.Text?.Trim() ?? string.Empty;
        service.DisplayName = _displayName.Text?.Trim() ?? string.Empty;
        service.BaseUrl = _baseUrl.Text?.Trim() ?? string.Empty;
        service.WorkingDirectory = NullIfWhiteSpace(_workingDirectory.Text);
        service.Executable = NullIfWhiteSpace(_executable.Text);
        service.Arguments = (_arguments.Text ?? string.Empty).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        RefreshServices();
        _services.SelectedItem = service;
    }

    private void AddService()
    {
        var list = _viewModel.Configuration!.ActiveProfile.Services;
        var service = new ServiceDefinition { Name = "NewService", DisplayName = "New service", BaseUrl = "http://localhost:5000", SortOrder = (list.Count + 1) * 10 };
        list.Add(service); RefreshServices(); _services.SelectedItem = service;
    }

    private void DeleteService()
    {
        if (_services.SelectedItem is ServiceDefinition service) _viewModel.Configuration!.ActiveProfile.Services.Remove(service);
        RefreshServices();
    }

    private async Task SaveAsync()
    {
        try
        {
            ApplySelectedService();
            var settings = _viewModel.Configuration!.GlobalSettings;
            settings.HealthPath = _healthPath.Text?.Trim() ?? "/health";
            settings.SwaggerPath = _swaggerPath.Text?.Trim() ?? "/swagger/v1/swagger.json";
            settings.RequestTimeoutSeconds = (int)(_timeout.Value ?? 5);
            settings.RefreshIntervalSeconds = (int)(_refresh.Value ?? 30);
            await _viewModel.SaveConfigurationAsync();
            Close();
        }
        catch (Exception exception) { _message.Text = exception.Message; }
    }

    private static Control Label(string text, Control control)
    {
        var panel = new StackPanel { Spacing = 3 };
        panel.Children.Add(new TextBlock { Text = text, FontSize = 12, Opacity = .7 }); panel.Children.Add(control);
        return panel;
    }

    private static string? NullIfWhiteSpace(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
