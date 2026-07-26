using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Orders.Infrastructure;
using ESoft.Orders.Infrastructure.Consumers;
using ESoft.Orders.Infrastructure.Messaging;
using ESoft.Orders.Infrastructure.Persistence;
using ESoft.Orders.Infrastructure.Sagas;
using ESoft.Orders.API;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddEsoftStructuredLogging();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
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
builder.Services.AddScoped<IOrderIntegrationEventPublisher, MassTransitOrderIntegrationEventPublisher>();
builder.Services.AddHttpClient<IProductQuoteProvider, HttpProductQuoteProvider>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Services:Products"]
        ?? throw new InvalidOperationException("Services:Products is required."));
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<CancelOrderConsumer>();
    config.AddConsumer<SendOrderNotificationConsumer>();
    config.AddDelayedMessageScheduler();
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
        cfg.Host(rabbit.GetValue("Host", "localhost"), "/", host =>
        {
            host.Username(rabbit.GetValue("Username", "guest")!);
            host.Password(rabbit.GetValue("Password", "guest")!);
        });

        cfg.UseDelayedMessageScheduler();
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
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapEsoftOperationalEndpoints();
app.Run();
