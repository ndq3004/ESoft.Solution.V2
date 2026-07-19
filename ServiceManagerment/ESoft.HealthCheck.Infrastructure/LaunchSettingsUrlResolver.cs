using System.Text.Json;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Infrastructure;

public sealed record LaunchSettingsDescriptor(
    string HttpUrl,
    string LaunchProfile,
    string ProjectPath,
    string WorkingDirectory);

public sealed class LaunchSettingsUrlResolver(string? solutionRoot = null)
{
    private readonly string? _solutionRoot = solutionRoot ?? FindSolutionRoot();

    public int SynchronizeDevelopmentServices(AppConfiguration configuration)
    {
        if (_solutionRoot is null) return 0;
        var development = configuration.Environments.FirstOrDefault(x =>
            string.Equals(x.Name, "Development", StringComparison.OrdinalIgnoreCase));
        if (development is null) return 0;

        var changes = 0;
        foreach (var service in development.Services)
        {
            var descriptor = ResolveDescriptor(service);
            if (descriptor is null) continue;
            if (!string.Equals(service.BaseUrl, descriptor.HttpUrl, StringComparison.OrdinalIgnoreCase))
            {
                service.BaseUrl = descriptor.HttpUrl;
                changes++;
            }
            if (string.IsNullOrWhiteSpace(service.WorkingDirectory))
            {
                service.WorkingDirectory = descriptor.WorkingDirectory;
                changes++;
            }
            if (string.IsNullOrWhiteSpace(service.Executable))
            {
                service.Executable = "dotnet";
                changes++;
            }
            var generatedArguments = new[]
            {
                "run", "--project", descriptor.ProjectPath,
                "--launch-profile", descriptor.LaunchProfile,
                "--", "--urls", descriptor.HttpUrl
            };
            if (service.Arguments.Count == 0 || IsGeneratedDotnetRunCommand(service))
            {
                if (!service.Arguments.SequenceEqual(generatedArguments, StringComparer.OrdinalIgnoreCase))
                {
                    service.Arguments = [.. generatedArguments];
                    changes++;
                }
            }
        }
        return changes;
    }

    private static bool IsGeneratedDotnetRunCommand(ServiceDefinition service) =>
        string.Equals(service.Executable, "dotnet", StringComparison.OrdinalIgnoreCase) &&
        service.Arguments.Count >= 5 &&
        string.Equals(service.Arguments[0], "run", StringComparison.OrdinalIgnoreCase) &&
        service.Arguments.Contains("--project", StringComparer.OrdinalIgnoreCase) &&
        service.Arguments.Contains("--launch-profile", StringComparer.OrdinalIgnoreCase);

    public string? Resolve(ServiceDefinition service)
    {
        return ResolveDescriptor(service)?.HttpUrl;
    }

    public LaunchSettingsDescriptor? ResolveDescriptor(ServiceDefinition service)
    {
        var launchSettingsPath = FindLaunchSettings(service);
        return launchSettingsPath is null ? null : ReadDescriptor(launchSettingsPath);
    }

    private string? FindLaunchSettings(ServiceDefinition service)
    {
        if (_solutionRoot is null) return null;
        var projectFolderNames = new[]
        {
            service.DisplayName,
            $"ESoft.{service.Name}",
            service.Name
        }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var folderName in projectFolderNames)
        {
            var folder = Directory.EnumerateDirectories(_solutionRoot, "*", SearchOption.TopDirectoryOnly)
                .FirstOrDefault(x => string.Equals(Path.GetFileName(x), folderName, StringComparison.OrdinalIgnoreCase));
            if (folder is null) continue;
            var candidates = Directory.EnumerateFiles(folder, "launchSettings.json", SearchOption.AllDirectories)
                .Where(x => x.Contains($"{Path.DirectorySeparatorChar}Properties{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.Contains(".API", StringComparison.OrdinalIgnoreCase))
                .ThenBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (candidates.Length > 0) return candidates[0];
        }
        return null;
    }

    private static LaunchSettingsDescriptor? ReadDescriptor(string path)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (!document.RootElement.TryGetProperty("profiles", out var profiles)) return null;
            var projectProfiles = profiles.EnumerateObject()
                .Where(x => x.Value.TryGetProperty("commandName", out var command) &&
                            string.Equals(command.GetString(), "Project", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            foreach (var profile in projectProfiles)
            {
                if (!profile.Value.TryGetProperty("applicationUrl", out var value)) continue;
                var url = value.GetString()?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault(x => x.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
                if (!Uri.TryCreate(url, UriKind.Absolute, out _)) continue;
                var projectDirectory = Directory.GetParent(Path.GetDirectoryName(path)!)?.FullName;
                if (projectDirectory is null) return null;
                var projectPath = Directory.EnumerateFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault();
                if (projectPath is null) return null;
                return new LaunchSettingsDescriptor(
                    url!.TrimEnd('/'),
                    profile.Name,
                    Path.GetFileName(projectPath),
                    projectDirectory);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (JsonException) { }
        return null;
    }

    private static string? FindSolutionRoot()
    {
        foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "ESoft.Solution.sln"))) return directory.FullName;
                directory = directory.Parent;
            }
        }
        return null;
    }
}
