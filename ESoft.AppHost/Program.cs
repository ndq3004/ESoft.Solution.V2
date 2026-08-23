using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration["AppHost:Profile"] ??= "Full";
builder.Configuration["Parameters:rabbitmq-user"] ??= "guest";
builder.Configuration["Parameters:rabbitmq-password"] ??= "guest";
#endif

var profile = builder.Configuration["AppHost:Profile"] ?? "Core";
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

if (!runOrderStressSystem)
{
    var cart = builder.AddProject<Projects.ESoft_Cart_API>("cart")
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
    AddOrderSystem(builder, products, gateway, includeFullSystem: runFullSystem);
}
else
{
    AddCoreDependencies(builder, products);
}

builder.Build().Run();

static void AddCoreDependencies(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<ProjectResource> products)
{
    var sql = builder.AddSqlServer("sqlserver")
        .WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent);
    var productsDatabase = sql.AddDatabase("Products");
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
        .WithReference(productsDatabase)
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(productsDatabase)
        .WaitFor(rabbitmq);
}

static void AddOrderSystem(
    IDistributedApplicationBuilder builder,
    IResourceBuilder<ProjectResource> products,
    IResourceBuilder<ProjectResource> gateway,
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

    var sql = builder.AddSqlServer("sqlserver")
        .WithDataVolume();
    var productsDatabase = sql.AddDatabase("Products");
    var ordersDatabase = sql.AddDatabase("Orders");
    var promotionsDatabase = sql.AddDatabase("Promotions");
    var paymentsDatabase = sql.AddDatabase("Payments");
    var inventoryDatabase = sql.AddDatabase("Inventory");
    var shippingDatabase = sql.AddDatabase("Shipping");

    var rabbitmqUser = builder.AddParameter("rabbitmq-user", secret: true);
    var rabbitmqPassword = builder.AddParameter("rabbitmq-password", secret: true);
    var rabbitmq = builder.AddRabbitMQ(
            "rabbitmq",
            rabbitmqUser,
            rabbitmqPassword)
        .WithManagementPlugin()
        .WithBindMount(Path.Combine(monitoringDirectory, "rabbitmq-enabled-plugins"), "/etc/rabbitmq/enabled_plugins", isReadOnly: true);
    var promotions = builder.AddProject<Projects.ESoft_Promotions_API>("promotions")
        .WithSharedSecurityConfiguration(builder.Configuration, "Promotions")
        .WithExternalHttpEndpoints()
        .WithReference(promotionsDatabase)
        .WaitFor(promotionsDatabase);
    var orders = builder.AddProject<Projects.ESoft_Orders_API>("orders")
        .WithSharedSecurityConfiguration(builder.Configuration, "Orders")
        .WithExternalHttpEndpoints()
        .WithReference(ordersDatabase)
        .WithReference(rabbitmq)
        .WithReference(products)
        .WithReference(promotions)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WithEnvironment("Services__Products", products.GetEndpoint("http"))
        .WithEnvironment("Services__Promotions", promotions.GetEndpoint("http"))
        .WaitFor(ordersDatabase)
        .WaitFor(rabbitmq);

    ConfigureOrderStressTelemetry(gateway, "esoft-gateway", collector);
    ConfigureOrderStressTelemetry(products, "esoft-products", collector);
    ConfigureOrderStressTelemetry(orders, "esoft-orders", collector);

    products
        .WithReference(productsDatabase)
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(productsDatabase)
        .WaitFor(rabbitmq);

    var payments = builder.AddProject<Projects.ESoft_Payments_Service>("payments")
        .WithReference(paymentsDatabase)
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(paymentsDatabase)
        .WaitFor(rabbitmq);
    var inventory = builder.AddProject<Projects.ESoft_Inventory_Worker>("inventory")
        .WithReference(inventoryDatabase)
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(inventoryDatabase)
        .WaitFor(rabbitmq);
    var shipping = builder.AddProject<Projects.ESoft_Shippings_Worker>("shipping")
        .WithReference(shippingDatabase)
        .WithReference(rabbitmq)
        .WithEnvironment("RabbitMq__Host", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Host))
        .WithEnvironment("RabbitMq__Port", rabbitmq.GetEndpoint("tcp").Property(EndpointProperty.Port))
        .WithEnvironment("RabbitMq__Username", rabbitmqUser)
        .WithEnvironment("RabbitMq__Password", rabbitmqPassword)
        .WaitFor(shippingDatabase)
        .WaitFor(rabbitmq);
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

    builder.AddRedis("redis")
        .WithDataVolume();

    var identity = builder.AddProject<Projects.ESoft_Identity_API>("identity")
        .WithSharedSecurityConfiguration(builder.Configuration, "Identity")
        .WithExternalHttpEndpoints();
    var crm = builder.AddProject<Projects.ESoft_CRM_API>("crm")
        .WithSharedSecurityConfiguration(builder.Configuration, "CRM")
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
    var signalr = builder.AddProject<Projects.ESoft_SignalR_API>("signalr")
        .WithSharedSecurityConfiguration(builder.Configuration, "SignalR")
        .WithExternalHttpEndpoints();

    builder.AddProject<Projects.ESoft_Payments_Worker>("legacy-payments-worker")
        .WithReference(rabbitmq);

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
