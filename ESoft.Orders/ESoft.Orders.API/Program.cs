using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Orders.Infrastructure;
using ESoft.Orders.Infrastructure.Consumers;
using ESoft.Orders.Infrastructure.Messaging;
using ESoft.Orders.Infrastructure.Persistence;
using ESoft.Orders.Infrastructure.Sagas;
using ESoft.Orders.Infrastructure.Checkout;
using ESoft.Orders.API;
using ESoft.Orders.API.Checkout;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options => options.AddPolicy("LocalWeb", policy => policy
    .WithOrigins("http://127.0.0.1:5173", "http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddHealthChecks()
    .AddDbContextCheck<OrdersDbContext>("orders-db", tags: ["ready"]);
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<CreateOrderCommand>());
builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Orders")
        ?? throw new InvalidOperationException("ConnectionStrings:Orders is required.")));
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<IOrderSubmissionStore, EfOrderSubmissionStore>();
builder.Services.AddScoped<IOrderUnitOfWork, EfOrderUnitOfWork>();
builder.Services.AddOptions<OrderWorkflowOptions>()
    .Bind(builder.Configuration.GetSection("OrderWorkflow"))
    .Validate(options =>
            options.InventoryTimeout >= TimeSpan.FromSeconds(10) &&
            options.PaymentTimeout >= TimeSpan.FromSeconds(10) &&
            options.ShippingTimeout >= TimeSpan.FromSeconds(10),
        "Workflow timeouts must be at least 10 seconds.")
    .Validate(options => options.MaximumRecoveryAttempts is >= 1 and <= 10,
        "MaximumRecoveryAttempts must be between 1 and 10.")
    .ValidateOnStart();
builder.Services.AddScoped<IOrderWorkflowRecoveryService, OrderWorkflowRecoveryService>();
builder.Services.AddHostedService<OrderWorkflowReconciliationWorker>();
builder.Services.AddSingleton<OrderWorkflowMetricsCollector>(serviceProvider =>
    new OrderWorkflowMetricsCollector(
        serviceProvider.GetRequiredService<IServiceScopeFactory>(),
        serviceProvider.GetRequiredService<ILogger<OrderWorkflowMetricsCollector>>()).Initialize());
builder.Services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<OrderWorkflowMetricsCollector>());
builder.Services.AddScoped<IOrderIntegrationEventPublisher, MassTransitOrderIntegrationEventPublisher>();
builder.Services.AddScoped<ICheckoutPricingCalculator, DeterministicCheckoutPricingCalculator>();
builder.Services.AddScoped<ICheckoutInventoryValidator, DeterministicCheckoutInventoryValidator>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<ICheckoutCartProvider, HttpCheckoutCartProvider>(client =>
{
    client.BaseAddress = builder.Configuration.GetESoftServiceUri("Cart");
});
builder.Services.AddHttpClient<IProductQuoteProvider, HttpProductQuoteProvider>(client =>
{
    client.BaseAddress = builder.Configuration.GetESoftServiceUri("Products");
});
builder.Services.AddHttpClient<IPromotionPricingProvider, HttpPromotionPricingProvider>(client =>
{
    client.BaseAddress = builder.Configuration.GetESoftServiceUri("Promotions");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient<ICustomerAddressResolver, CustomerAddressResolver>(client =>
{
    client.BaseAddress = builder.Configuration.GetESoftServiceUri("CRM");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<CancelOrderConsumer>();
    config.AddConsumer<SendOrderNotificationConsumer>();
    config.AddEntityFrameworkOutbox<OrdersDbContext>(outbox =>
    {
        outbox.UseSqlServer();
        outbox.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
        outbox.UseBusOutbox();
    });
    config.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .EntityFrameworkRepository(repository =>
        {
            repository.ConcurrencyMode = ConcurrencyMode.Optimistic;
            repository.ExistingDbContext<OrdersDbContext>();
            repository.UseSqlServer();
        });

    config.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(
            rabbit.GetValue("Host", "localhost"),
            rabbit.GetValue<ushort>("Port", 5672),
            rabbit.GetValue("VirtualHost", "/"),
            host =>
        {
            host.Username(rabbit.GetValue("Username", "guest")!);
            host.Password(rabbit.GetValue("Password", "guest")!);
        });

        cfg.UseMessageRetry(retry =>
        {
            retry.Ignore<ArgumentException>();
            retry.Ignore<InvalidOperationException>();
            retry.Ignore<KeyNotFoundException>();
            retry.Incremental(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));
        });
        cfg.ConfigureEndpoints(context);
    });
    config.AddConfigureEndpointsCallback((context, _, endpoint) =>
        endpoint.UseEntityFrameworkOutbox<OrdersDbContext>(context));
});

var app = builder.Build();
app.UseEsoftApiFoundation();

if (app.Environment.IsDevelopment())
    app.UseCors("LocalWeb");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseEsoftRateLimiting();
app.UseAuthorization();
app.MapControllers();
app.MapESoftDefaultEndpoints();
app.Run();
