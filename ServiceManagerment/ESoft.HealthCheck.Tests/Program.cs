using System.Net;
using System.Text;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;
using ESoft.HealthCheck.Infrastructure;

var tests = new (string Name, Func<Task> Run)[]
{
    ("Configuration rejects invalid URLs", InvalidUrlIsRejected),
    ("Healthy payload is parsed", HealthyPayloadIsParsed),
    ("Slow success becomes degraded", SlowSuccessIsDegraded),
    ("HTTP failure becomes unhealthy", HttpFailureIsUnhealthy),
    ("Unowned process cannot be stopped", UnownedProcessCannotBeStopped),
    ("Ignored Stop is written to process logs", IgnoredStopIsLogged),
    ("Invalid Start is written to process logs", InvalidStartIsLogged),
    ("Development URL is read from launchSettings", DevelopmentUrlComesFromLaunchSettings),
    ("Computed configuration properties are not serialized", ComputedPropertiesAreNotSerialized)
};

var failures = 0;
foreach (var test in tests)
{
    try { await test.Run(); Console.WriteLine($"PASS {test.Name}"); }
    catch (Exception exception) { failures++; Console.WriteLine($"FAIL {test.Name}: {exception.Message}"); }
}
Console.WriteLine($"{tests.Length - failures}/{tests.Length} tests passed.");
return failures == 0 ? 0 : 1;

static Task InvalidUrlIsRejected()
{
    var config = new AppConfiguration { Environments = [new EnvironmentProfile { Services = [new ServiceDefinition { Id = "x", Name = "X", BaseUrl = "not-a-url" }] }] };
    Assert(ConfigurationValidator.Validate(config).Any(x => x.Contains("invalid base URL")), "Expected URL validation error.");
    return Task.CompletedTask;
}

static async Task HealthyPayloadIsParsed()
{
    var service = CreateService();
    var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent("{\"status\":\"Healthy\",\"entries\":{\"database\":{\"status\":\"Healthy\",\"duration\":\"00:00:00.01\"}}}", Encoding.UTF8, "application/json")
    });
    var result = await new HttpHealthCheckService(new HttpClient(handler)).CheckAsync(service, new HealthCheckSettings(), CancellationToken.None);
    Assert(result.Status == HealthState.Healthy, $"Expected Healthy, got {result.Status}.");
    Assert(result.Dependencies.Count == 1, "Expected one dependency.");
}

static async Task SlowSuccessIsDegraded()
{
    var handler = new StubHandler(async (_, token) => { await Task.Delay(30, token); return new HttpResponseMessage(HttpStatusCode.OK); });
    var settings = new HealthCheckSettings { DegradedResponseTimeMs = 1 };
    var result = await new HttpHealthCheckService(new HttpClient(handler)).CheckAsync(CreateService(), settings, CancellationToken.None);
    Assert(result.Status == HealthState.Degraded, $"Expected Degraded, got {result.Status}.");
}

static async Task HttpFailureIsUnhealthy()
{
    var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    var result = await new HttpHealthCheckService(new HttpClient(handler)).CheckAsync(CreateService(), new HealthCheckSettings(), CancellationToken.None);
    Assert(result.Status == HealthState.Unhealthy, $"Expected Unhealthy, got {result.Status}.");
}

static async Task UnownedProcessCannotBeStopped()
{
    await using var manager = new ServiceProcessManager();
    var result = await manager.StopAsync("external", TimeSpan.FromMilliseconds(10), CancellationToken.None);
    Assert(result.State == ProcessState.NotRunning && result.ProcessId is null, "Unowned process must not be stopped.");
}

static async Task IgnoredStopIsLogged()
{
    await using var manager = new ServiceProcessManager();
    await manager.StopAsync("external", TimeSpan.FromMilliseconds(10), CancellationToken.None);
    Assert(manager.GetLogs().Any(x => x.ServiceId == "external" && x.Message.Contains("Stop skipped")), "Expected ignored Stop log entry.");
}

static async Task InvalidStartIsLogged()
{
    await using var manager = new ServiceProcessManager();
    var service = CreateService();
    await manager.StartAsync(service, new HealthCheckSettings(), CancellationToken.None);
    Assert(manager.GetLogs().Any(x => x.ServiceId == service.Id && x.Level == ProcessLogLevel.Error && x.Message.Contains("no executable")), "Expected invalid Start log entry.");
}

static Task DevelopmentUrlComesFromLaunchSettings()
{
    var root = Path.Combine(Path.GetTempPath(), $"esoft-launchsettings-{Guid.NewGuid():N}");
    try
    {
        var properties = Path.Combine(root, "ESoft.Cart", "ESoft.Cart.API", "Properties");
        Directory.CreateDirectory(properties);
        File.WriteAllText(Path.Combine(Directory.GetParent(properties)!.FullName, "ESoft.Cart.API.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        File.WriteAllText(Path.Combine(properties, "launchSettings.json"), """
        {
          "profiles": {
            "ESoft.Cart.API": {
              "commandName": "Project",
              "applicationUrl": "https://localhost:7001;http://localhost:7002"
            }
          }
        }
        """);
        var developmentService = new ServiceDefinition { Id = "cart", Name = "Cart", DisplayName = "ESoft.Cart", BaseUrl = "http://localhost:1" };
        var uatService = new ServiceDefinition { Id = "cart", Name = "Cart", DisplayName = "ESoft.Cart", BaseUrl = "https://uat.example.test" };
        var configuration = new AppConfiguration
        {
            Environments =
            [
                new EnvironmentProfile { Name = "Development", Services = [developmentService] },
                new EnvironmentProfile { Name = "UAT", Services = [uatService] }
            ]
        };
        var changes = new LaunchSettingsUrlResolver(root).SynchronizeDevelopmentServices(configuration);
        Assert(changes == 4, "Expected URL, working directory, executable, and arguments to be synchronized.");
        Assert(developmentService.BaseUrl == "http://localhost:7002", $"Unexpected Development URL: {developmentService.BaseUrl}");
        Assert(developmentService.Executable == "dotnet", "Expected dotnet executable.");
        Assert(developmentService.WorkingDirectory?.EndsWith("ESoft.Cart.API", StringComparison.OrdinalIgnoreCase) == true, "Expected API project working directory.");
        Assert(developmentService.Arguments.SequenceEqual(["run", "--project", "ESoft.Cart.API.csproj", "--launch-profile", "ESoft.Cart.API", "--", "--urls", "http://localhost:7002"]), "Unexpected dotnet run arguments.");
        Assert(uatService.BaseUrl == "https://uat.example.test", "UAT URL must not be changed.");
        return Task.CompletedTask;
    }
    finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
}

static Task ComputedPropertiesAreNotSerialized()
{
    var configuration = new AppConfiguration
    {
        Environments = [new EnvironmentProfile { Services = [CreateService()] }]
    };
    var json = System.Text.Json.JsonSerializer.Serialize(configuration, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
    Assert(!json.Contains("activeProfile", StringComparison.OrdinalIgnoreCase), "ActiveProfile must not be serialized.");
    Assert(!json.Contains("displayLabel", StringComparison.OrdinalIgnoreCase), "DisplayLabel must not be serialized.");
    return Task.CompletedTask;
}

static ServiceDefinition CreateService() => new() { Id = "test", Name = "Test", BaseUrl = "http://localhost:5000" };
static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

sealed class StubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;
    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) => _handler = (request, _) => Task.FromResult(handler(request));
    public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) => _handler = handler;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => _handler(request, cancellationToken);
}
