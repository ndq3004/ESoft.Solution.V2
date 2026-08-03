using System.Net;
using System.Security.Claims;
using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Products.Infrastructure.Persistence;
using ESoft.ServiceDefaults;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace ESoft.P7.Tests;

public sealed class ServiceDefaultsTests
{
    [Fact]
    public void ConfiguredAndLogicalServiceUrisAreBothSupported()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Services:Products"] = "http://localhost:5101"
            })
            .Build();

        Assert.Equal(
            new Uri("http://localhost:5101"),
            configuration.GetESoftServiceUri("Products"));

        var empty = new ConfigurationBuilder().Build();
        Assert.Equal(
            new Uri("https+http://products"),
            empty.GetESoftServiceUri("Products"));
    }

    [Fact]
    public async Task SafeHttpCallRetriesButUnsafeCallDoesNot()
    {
        var getHandler = new SequenceHandler(
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.OK);
        using var getHost = BuildHttpHost("safe", getHandler);
        var getClient = getHost.Services.GetRequiredService<IHttpClientFactory>().CreateClient("safe");

        var getResponse = await getClient.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(2, getHandler.CallCount);

        var postHandler = new SequenceHandler(
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.OK);
        using var postHost = BuildHttpHost("unsafe", postHandler);
        var postClient = postHost.Services.GetRequiredService<IHttpClientFactory>().CreateClient("unsafe");

        var postResponse = await postClient.PostAsync("/", content: null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, postResponse.StatusCode);
        Assert.Equal(1, postHandler.CallCount);
    }

    [Fact]
    public async Task RateLimiterIsolatesAuthenticatedCustomersAndAnonymousIps()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Operational:RateLimiting:PermitLimit"] = "2",
                ["Operational:RateLimiting:WindowSeconds"] = "60"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEsoftApiFoundation(configuration);
        await using var provider = services.BuildServiceProvider();
        var limiter = provider.GetRequiredService<IOptions<RateLimiterOptions>>()
            .Value.GlobalLimiter!;

        var customerA = AuthenticatedContext("customer-a", "10.0.0.1");
        Assert.True((await limiter.AcquireAsync(customerA)).IsAcquired);
        Assert.True((await limiter.AcquireAsync(customerA)).IsAcquired);
        Assert.False((await limiter.AcquireAsync(customerA)).IsAcquired);

        var customerB = AuthenticatedContext("customer-b", "10.0.0.1");
        Assert.True((await limiter.AcquireAsync(customerB)).IsAcquired);

        var anonymousA = AnonymousContext("10.0.0.2");
        Assert.True((await limiter.AcquireAsync(anonymousA)).IsAcquired);
        Assert.True((await limiter.AcquireAsync(anonymousA)).IsAcquired);
        Assert.False((await limiter.AcquireAsync(anonymousA)).IsAcquired);

        Assert.True((await limiter.AcquireAsync(AnonymousContext("10.0.0.3"))).IsAcquired);
    }

    [Fact]
    public void ApiPipelinesAuthenticateBeforeRateLimitingAndAuthorizeAfter()
    {
        foreach (var file in ApiProgramFiles())
        {
            var source = File.ReadAllText(file);
            var authentication = source.IndexOf("app.UseAuthentication()", StringComparison.Ordinal);
            var limiting = source.IndexOf("app.UseEsoftRateLimiting()", StringComparison.Ordinal);
            var authorization = source.IndexOf("app.UseAuthorization()", StringComparison.Ordinal);

            Assert.True(authentication >= 0, $"Authentication missing in {file}");
            Assert.True(limiting > authentication, $"Rate limiting must follow authentication in {file}");
            Assert.True(authorization > limiting, $"Authorization must follow rate limiting in {file}");
        }
    }

    [Fact]
    public void OnlyDeveloperAppHostReferencesAspireHosting()
    {
        var root = SolutionRoot();
        var appHostProject = Path.Combine(root, "ESoft.AppHost", "ESoft.AppHost.csproj");
        var projectFiles = Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}"))
            .Where(path => !Path.GetFullPath(path).Equals(
                Path.GetFullPath(appHostProject),
                StringComparison.OrdinalIgnoreCase));

        foreach (var project in projectFiles)
            Assert.DoesNotContain("Aspire.Hosting", File.ReadAllText(project), StringComparison.OrdinalIgnoreCase);

        Assert.True(File.Exists(appHostProject));
        Assert.Contains(
            "Aspire.Hosting.AppHost",
            File.ReadAllText(appHostProject),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AppHostCentralizesLocalSecurityConfigurationForEveryApi()
    {
        var root = SolutionRoot();
        var appHostProgram = File.ReadAllText(Path.Combine(root, "ESoft.AppHost", "Program.cs"));
        var appHostSettings = File.ReadAllText(Path.Combine(root, "ESoft.AppHost", "appsettings.json"));
        var apiNames = new[]
        {
            "Gateway", "Products", "Cart", "Orders", "Identity",
            "CRM", "Promotions", "Search", "Notifications", "SignalR"
        };

        Assert.Contains("\"SharedSecurity\"", appHostSettings, StringComparison.Ordinal);
        Assert.Contains("\"Authentication\"", appHostSettings, StringComparison.Ordinal);
        foreach (var apiName in apiNames)
        {
            Assert.Contains(
                $".WithSharedSecurityConfiguration(builder.Configuration, \"{apiName}\")",
                appHostProgram,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ProductsStartsWithoutAppHostAndExposesDefaultHealthEndpoints()
    {
        const string connectionString = "Data Source=P7IndependentProducts;Mode=Memory;Cache=Shared";
        await using var keepAlive = new SqliteConnection(connectionString);
        await keepAlive.OpenAsync();
        await using (var db = new ProductsDbContext(
                         new DbContextOptionsBuilder<ProductsDbContext>().UseSqlite(connectionString).Options))
            await db.Database.EnsureCreatedAsync();

        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder
                .UseEnvironment("Testing")
                .UseSetting("Messaging:Transport", "InMemory")
                .ConfigureLogging(logging => logging.ClearProviders())
                .ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<ProductsDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<ProductsDbContext>>();
                    services.RemoveAll<ProductsDbContext>();
                    services.AddDbContext<ProductsDbContext>(options => options.UseSqlite(connectionString));
                }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task ExhaustedAnonymousQuotaReturnsProblemDetails429()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("Operational:RateLimiting:PermitLimit", "1");
                builder.UseSetting("Operational:RateLimiting:WindowSeconds", "60");
                builder.ConfigureLogging(logging => logging.ClearProviders());
            });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        var rejected = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task LogicalServiceNameResolvesFromConfiguration()
    {
        var capture = new CaptureHandler();
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Services:catalog:http:0"] = "localhost:5151",
            ["Operational:HttpResilience:RetryMaxAttempts"] = "1"
        });
        builder.AddESoftServiceDefaults();
        builder.Services.AddHttpClient("catalog", client =>
            client.BaseAddress = new Uri("http://catalog"))
            .ConfigurePrimaryHttpMessageHandler(() => capture);
        using var host = builder.Build();
        var client = host.Services.GetRequiredService<IHttpClientFactory>().CreateClient("catalog");

        await client.GetAsync("/products");

        Assert.Equal("localhost", capture.RequestUri?.Host);
        Assert.Equal(5151, capture.RequestUri?.Port);
    }

    private static IHost BuildHttpHost(string clientName, HttpMessageHandler handler)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Operational:HttpResilience:RetryDelayMilliseconds"] = "10"
        };
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.AddESoftServiceDefaults();
        builder.Services.AddHttpClient(clientName, client =>
            client.BaseAddress = new Uri("http://localhost"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        return builder.Build();
    }

    private static DefaultHttpContext AuthenticatedContext(string customerId, string ip)
    {
        var context = AnonymousContext(ip);
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(EsoftClaims.CustomerId, customerId)],
            authenticationType: "P7Tests"));
        return context;
    }

    private static DefaultHttpContext AnonymousContext(string ip)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        return context;
    }

    private static IEnumerable<string> ApiProgramFiles()
    {
        var root = SolutionRoot();
        return Directory.EnumerateFiles(root, "Program.cs", SearchOption.AllDirectories)
            .Where(path =>
                path.Contains($"{Path.DirectorySeparatorChar}ESoft.", StringComparison.Ordinal) &&
                File.ReadAllText(path).Contains("AddEsoftApiFoundation", StringComparison.Ordinal));
    }

    private static string SolutionRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ESoft.Solution.sln")))
            directory = directory.Parent;
        return directory?.FullName
            ?? throw new InvalidOperationException("Solution root was not found.");
    }

    private sealed class SequenceHandler(params HttpStatusCode[] statuses) : HttpMessageHandler
    {
        private int _callCount;
        public int CallCount => _callCount;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var index = Interlocked.Increment(ref _callCount) - 1;
            var status = statuses[Math.Min(index, statuses.Length - 1)];
            return Task.FromResult(new HttpResponseMessage(status)
            {
                RequestMessage = request
            });
        }
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                RequestMessage = request
            });
        }
    }
}
