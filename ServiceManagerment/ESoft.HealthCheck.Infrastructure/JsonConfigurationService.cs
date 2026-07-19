using System.Text.Json;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Infrastructure;

public sealed class JsonConfigurationService : IConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly LaunchSettingsUrlResolver _launchSettingsUrlResolver;

    public JsonConfigurationService(string? configurationPath = null, string? solutionRoot = null)
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        ConfigurationPath = configurationPath ?? Path.Combine(root, "ESoft", "HealthCheck", "services.json");
        _launchSettingsUrlResolver = new LaunchSettingsUrlResolver(solutionRoot);
    }

    public string ConfigurationPath { get; }

    public async Task<AppConfiguration> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(ConfigurationPath))
        {
            var defaults = CreateDefault();
            _launchSettingsUrlResolver.SynchronizeDevelopmentServices(defaults);
            await SaveAsync(defaults, cancellationToken);
            return defaults;
        }

        AppConfiguration configuration;
        await using (var stream = File.OpenRead(ConfigurationPath))
        {
            configuration = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, JsonOptions, cancellationToken)
                ?? throw new InvalidDataException("The configuration file is empty.");
        }
        var synchronizedSettingCount = _launchSettingsUrlResolver.SynchronizeDevelopmentServices(configuration);
        var errors = ConfigurationValidator.Validate(configuration);
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        if (synchronizedSettingCount > 0) await SaveAsync(configuration, cancellationToken);
        return configuration;
    }

    public async Task SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var errors = ConfigurationValidator.Validate(configuration);
        if (errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));

        var directory = Path.GetDirectoryName(ConfigurationPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = ConfigurationPath + ".tmp";
        var backupPath = ConfigurationPath + ".bak";
        await using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
        {
            await JsonSerializer.SerializeAsync(stream, configuration, JsonOptions, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }
        if (File.Exists(ConfigurationPath)) File.Replace(temporaryPath, ConfigurationPath, backupPath, true);
        else File.Move(temporaryPath, ConfigurationPath);
    }

    private static AppConfiguration CreateDefault() => new()
    {
        Environments =
        [
            new EnvironmentProfile
            {
                Name = "Development",
                Services =
                [
                    new() { Id = "cart", Name = "Cart", DisplayName = "ESoft.Cart", BaseUrl = "http://localhost:5001", SortOrder = 10 },
                    new() { Id = "identity", Name = "Identity", DisplayName = "ESoft.Identity", BaseUrl = "http://localhost:5002", SortOrder = 20 },
                    new() { Id = "orders", Name = "Orders", DisplayName = "ESoft.Orders", BaseUrl = "http://localhost:5005", SortOrder = 30 }
                ]
            },
            new EnvironmentProfile { Name = "UAT" },
            new EnvironmentProfile { Name = "Production" }
        ]
    };
}
