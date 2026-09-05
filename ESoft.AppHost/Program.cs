using Aspire.Hosting;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration["AppHost:Profile"] ??= "Full";
builder.Configuration["Parameters:rabbitmq-user"] ??= "guest";
builder.Configuration["Parameters:rabbitmq-password"] ??= "guest";
builder.Configuration["ConnectionStrings:LocalSqlServer"] ??= "Server=QUANPRO\\SQLEXPRESS;User Id=sa;Password=Q@30041998;TrustServerCertificate=True";
#endif

var profile = builder.Configuration["AppHost:Profile"] ?? "Core";
var databaseMode = GetDatabaseMode(builder.Configuration);
var runFullSystem = profile.Equals("Full", StringComparison.OrdinalIgnoreCase);
var runOrderStressSystem = profile.Equals("OrderStress", StringComparison.OrdinalIgnoreCase);

if (!runFullSystem
    && !runOrderStressSystem
    && !profile.Equals("Core", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        $"Unsupported AppHost profile '{profile}'. Supported profiles: Core, OrderStress, Full.");
}

var products = builder.AddProject<Projects.ESoft_Products_API>("products-app")
    .WithSharedSecurityConfiguration(builder.Configuration, "Products")
    .WithExternalHttpEndpoints();

var gateway = builder.AddProject<Projects.ESoft_Gateway>("gateway")
    .WithSharedSecurityConfiguration(builder.Configuration, "Gateway")
    .WithExternalHttpEndpoints()
    .WithReference(products)
    .WithEnvironment(
        "ReverseProxy__Clusters__products__Destinations__primary__Address",
        products.GetEndpoint("http"));

IResourceBuilder<ProjectResource>? cart = null;
if (!runOrderStressSystem)
{
    cart = builder.AddProject<Projects.ESoft_Cart_API>("cart-api")
        .WithSharedSecurityConfiguration(builder.Configuration, "Cart")
        .WithExternalHttpEndpoints()
        .WithReference(products)
        .WithEnvironment("Services__Products", products.GetEndpoint("http"));

    gateway
        .WithReference(cart)
        .WithEnvironment(
            "ReverseProxy__Clusters__cart__Destinations__primary__Address",
            cart.GetEndpoint("http"));
}

if (runFullSystem || runOrderStressSystem)
{
    AddOrderSystem(builder, products, gateway, cart, databaseMode, includeFullSystem: runFullSystem);
}
else
{
    AddCoreDependencies(builder, products, databaseMode);
}

builder.Build().Run();

static void AddCoreDependencies(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<ProjectResource> products,
    DatabaseMode databaseMode)
{
    var databases = AddDatabases(builder, databaseMode, usePersistentManagedSql: true, "Products");
    var rabbitmqUser = builder.AddParameter("rabbitmq-user", secret: true);
    var rabbitmqPassword = builder.AddParameter("rabbitmq-password", secret: true);
    var rabbitmq = builder.AddRabbitMQ(
            "rabbitmq",
            rabbitmqUser,
            rabbitmqPassword)
        .WithManagementPlugin();
    Console.WriteLine(
    $"RabbitMQ Host: {builder.Configuration["RabbitMq:Host"]}");
    products
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(rabbitmq);
    databases["Products"](products);
}

static void AddOrderSystem(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<ProjectResource> products,
    IResourceBuilder<ProjectResource> gateway,
    IResourceBuilder<ProjectResource>? cart,
    DatabaseMode databaseMode,
    bool includeFullSystem)
{
    var monitoringDirectory = Path.Combine(AppContext.BaseDirectory, "monitoring");
    var collector = builder.AddContainer("otel-collector", "otel/opentelemetry-collector-contrib", "0.110.0")
        .WithBindMount(Path.Combine(monitoringDirectory, "otel-collector.yaml"), "/etc/otelcol-contrib/config.yaml", isReadOnly: true)
        .WithHttpEndpoint(targetPort: 4318, name: "otlp-http")
        .WithHttpEndpoint(targetPort: 9464, name: "prometheus");
    var prometheus = builder.AddContainer("prometheus", "prom/prometheus", "v2.54.1")
        .WithBindMount(Path.Combine(monitoringDirectory, "prometheus.yaml"), "/etc/prometheus/prometheus.yml", isReadOnly: true)
        .WithHttpEndpoint(targetPort: 9090, name: "http");
    var grafana = builder.AddContainer("grafana", "grafana/grafana", "11.2.0")
        .WithBindMount(Path.Combine(monitoringDirectory, "grafana"), "/etc/grafana/provisioning", isReadOnly: true)
        .WithEnvironment("GF_AUTH_ANONYMOUS_ENABLED", "true")
        .WithEnvironment("GF_AUTH_ANONYMOUS_ORG_ROLE", "Admin")
        .WithHttpEndpoint(targetPort: 3000, name: "http");

    var databases = AddDatabases(
        builder,
        databaseMode,
        usePersistentManagedSql: false,
        "Products",
        "Orders",
        "Promotions",
        "Payments",
        "Inventory",
        "Shipping");

    var rabbitmqUser = builder.AddParameter("rabbitmq-user", secret: true);
    var rabbitmqPassword = builder.AddParameter("rabbitmq-password", secret: true);
    var rabbitmq = builder.AddRabbitMQ(
            "rabbitmq",
            rabbitmqUser,
            rabbitmqPassword)
        .WithManagementPlugin()
        .WithBindMount(Path.Combine(monitoringDirectory, "rabbitmq-enabled-plugins"), "/etc/rabbitmq/enabled_plugins", isReadOnly: true);
    var promotions = builder.AddProject<Projects.ESoft_Promotions_API>("promotions-api")
        .WithSharedSecurityConfiguration(builder.Configuration, "Promotions")
        .WithExternalHttpEndpoints();
    databases["Promotions"](promotions);
    var orders = builder.AddProject<Projects.ESoft_Orders_API>("orders-api")
        .WithSharedSecurityConfiguration(builder.Configuration, "Orders")
        .WithExternalHttpEndpoints()
        .WithReference(rabbitmq)
        .WithReference(products)
        .WithReference(promotions)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WithEnvironment("Services__Products", products.GetEndpoint("http"))
        .WithEnvironment("Services__Promotions", promotions.GetEndpoint("http"))
        .WaitFor(rabbitmq);
    databases["Orders"](orders);

    ConfigureOrderStressTelemetry(gateway, "esoft-gateway", collector);
    ConfigureOrderStressTelemetry(products, "esoft-products", collector);
    ConfigureOrderStressTelemetry(orders, "esoft-orders", collector);

    products
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(rabbitmq);
    databases["Products"](products);

    var payments = builder.AddProject<Projects.ESoft_Payments_Service>("payments-api")
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(rabbitmq);
    databases["Payments"](payments);
    var inventory = builder.AddProject<Projects.ESoft_Inventory_Worker>("inventory-api")
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(rabbitmq);
    databases["Inventory"](inventory);
    var shipping = builder.AddProject<Projects.ESoft_Shippings_Worker>("shipping-api")
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(rabbitmq);
    databases["Shipping"](shipping);
    ConfigureOrderStressTelemetry(payments, "esoft-payments", collector);
    ConfigureOrderStressTelemetry(inventory, "esoft-inventory", collector);
    ConfigureOrderStressTelemetry(shipping, "esoft-shipping", collector);
    gateway
        .WithReference(orders)
        .WithReference(promotions)
        .WithEnvironment("ReverseProxy__Clusters__orders__Destinations__primary__Address", orders.GetEndpoint("http"))
        .WithEnvironment("ReverseProxy__Clusters__promotions__Destinations__primary__Address", promotions.GetEndpoint("http"));

    if (!includeFullSystem)
    {
        return;
    }

    if (cart is null)
        throw new InvalidOperationException("The Full AppHost profile requires Cart.");

    builder.AddRedis("redis")
        .WithDataVolume();

    var identity = builder.AddProject<Projects.ESoft_Identity_API>("identity")
        .WithSharedSecurityConfiguration(builder.Configuration, "Identity")
        .WithExternalHttpEndpoints();
    var crm = builder.AddProject<Projects.ESoft_CRM_API>("crm")
        .WithSharedSecurityConfiguration(builder.Configuration, "CRM")
        .WithReference(products)
        .WithReference(cart)
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WithEnvironment("Services__Products", products.GetEndpoint("http"))
        .WithEnvironment("Services__Cart", cart.GetEndpoint("http"))
        .WithExternalHttpEndpoints();
    var search = builder.AddProject<Projects.ESoft_Search_API>("search")
        .WithSharedSecurityConfiguration(builder.Configuration, "Search")
        .WithExternalHttpEndpoints()
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(rabbitmq);
    var notifications = builder.AddProject<Projects.ESoft_Notifications_API>("notifications")
        .WithSharedSecurityConfiguration(builder.Configuration, "Notifications")
        .WithExternalHttpEndpoints();
    crm.WithReference(notifications)
        .WithEnvironment("Services__Notifications", notifications.GetEndpoint("http"));
    var signalr = builder.AddProject<Projects.ESoft_SignalR_API>("signalr")
        .WithSharedSecurityConfiguration(builder.Configuration, "SignalR")
        .WithExternalHttpEndpoints();

    gateway
        .WithReference(identity)
        .WithReference(crm)
        .WithReference(search)
        .WithReference(notifications)
        .WithReference(signalr)
        .WithEnvironment("ReverseProxy__Clusters__identity__Destinations__primary__Address", identity.GetEndpoint("http"))
        .WithEnvironment("ReverseProxy__Clusters__crm__Destinations__primary__Address", crm.GetEndpoint("http"))
        .WithEnvironment("ReverseProxy__Clusters__search__Destinations__primary__Address", search.GetEndpoint("http"))
        .WithEnvironment("ReverseProxy__Clusters__notifications__Destinations__primary__Address", notifications.GetEndpoint("http"))
        .WithEnvironment("ReverseProxy__Clusters__signalr__Destinations__primary__Address", signalr.GetEndpoint("http"));
}

static IReadOnlyDictionary<string, Action<IResourceBuilder<ProjectResource>>> AddDatabases(
    IDistributedApplicationBuilder builder,
    DatabaseMode databaseMode,
    bool usePersistentManagedSql,
    params string[] databaseNames)
{
    var references = new Dictionary<string, Action<IResourceBuilder<ProjectResource>>>(
        StringComparer.OrdinalIgnoreCase);

    if (databaseMode == DatabaseMode.Managed)
    {
        var sql = builder.AddSqlServer("sqlserver")
            .WithDataVolume();
        if (usePersistentManagedSql)
        {
            sql.WithLifetime(ContainerLifetime.Persistent);
        }

        foreach (var databaseName in databaseNames)
        {
            var database = sql.AddDatabase(databaseName);
            references.Add(databaseName, project =>
                project.WithReference(database).WaitFor(database));
        }

        return references;
    }

    var localSqlServer = builder.AddConnectionString("LocalSqlServer");
    foreach (var databaseName in databaseNames)
    {
        var physicalDatabaseName = $"ESoft_{databaseName}";
        var database = builder.AddConnectionString(
            databaseName,
            ReferenceExpression.Create(
                $"{localSqlServer};Initial Catalog={physicalDatabaseName}"));
        references.Add(databaseName, project => project.WithReference(database));
    }

    return references;
}

static DatabaseMode GetDatabaseMode(IConfiguration configuration)
{
    var configuredMode = configuration["AppHost:DatabaseMode"] ?? "Managed";
    if (Enum.TryParse<DatabaseMode>(configuredMode, ignoreCase: true, out var mode))
    {
        return mode;
    }

    throw new InvalidOperationException(
        $"Unsupported AppHost database mode '{configuredMode}'. Supported modes: Managed, Local.");
}

static void ConfigureOrderStressTelemetry<T>(
    IResourceBuilder<T> service,
    string serviceName,
    IResourceBuilder<ContainerResource> collector)
    where T : IResourceWithEnvironment
{
    service
        .WithEnvironment("OTEL_SERVICE_NAME", serviceName)
        .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", collector.GetEndpoint("otlp-http"))
        .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
}

enum DatabaseMode
{
    Managed,
    Local
}
