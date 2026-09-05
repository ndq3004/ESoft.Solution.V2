using Esoft.Core;
using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.CRM.API;
using ESoft.CRM.Application.Handlers;
using ESoft.CRM.Domain.Interfaces.CRM;
using ESoft.CRM.Domain.Interfaces.IRepository;
using ESoft.CRM.Domain.Interfaces.Messaging;
using ESoft.CRM.Infrastructure.ExternalClients;
using ESoft.CRM.Infrastructure.Messaging;
using ESoft.CRM.Infrastructure.Persistence;
using ESoft.CRM.Infrastructure.Persistence.Repository;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Azure.Messaging.ServiceBus;
using ESoft.CRM.Application.Behaviors;
using ESoft.CRM.Application.Wishlists;
using ESoft.CRM.API.Wishlists;
using MediatR;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();

// Add services to the container.
builder.Services.AddControllers();

//Common
builder.Services.ConfigurePerService();

//builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

builder.Services.AddDbContext<WriteDbContext>(options =>
{
    options.UseSqlServer(builder
                            .Configuration
                            .GetConnectionString("WriteDb")
                            ?? throw new InvalidOperationException("ConnectionStrings:WriteDb is required."));
});
                            //.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)); // read-only

//builder.Services.AddDbContext<ReadDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultReadConnection")));

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<VariantBasePriceChangedWishlistConsumer>();
    config.AddConsumer<VariantAvailabilityChangedWishlistConsumer>();
    var useInMemory = builder.Environment.IsEnvironment("Testing") &&
        string.Equals(builder.Configuration["Messaging:Transport"], "InMemory", StringComparison.OrdinalIgnoreCase);
    if (useInMemory) config.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
    else config.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(rabbit.GetValue("Host", "localhost"), rabbit.GetValue<ushort>("Port", 5672), rabbit.GetValue("VirtualHost", "/"), h =>
        { h.Username(rabbit.GetValue("Username", "guest")!); h.Password(rabbit.GetValue("Password", "guest")!); });
        cfg.UseMessageRetry(retry => retry.Incremental(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)));
        cfg.ConfigureEndpoints(context);
    });
});

// Add common

// Add independent services
builder.Services.AddSingleton<ICRMServiceClient, CRMServiceClient>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<IWishlistCatalogClient, HttpWishlistCatalogClient>((services, client) =>
{
    var address = services.GetRequiredService<IConfiguration>()["Services:Products"]
        ?? throw new InvalidOperationException("Services:Products is required for wishlist catalog enrichment.");
    client.BaseAddress = new Uri(address);
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient<IWishlistCartClient, HttpWishlistCartClient>((services, client) =>
{
    var address = services.GetRequiredService<IConfiguration>()["Services:Cart"]
        ?? throw new InvalidOperationException("Services:Cart is required for wishlist move-to-cart.");
    client.BaseAddress = new Uri(address);
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<ServiceBusClient>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("ServiceBus");
    return new ServiceBusClient(connectionString, new ServiceBusClientOptions {
        TransportType = ServiceBusTransportType.AmqpWebSockets
    });
});

builder.Services.AddScoped(typeof(IWriteRepository<>), typeof(WriteRepository<>));
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IMessageBus, MassTransitMessagingBroker>();
builder.Services.AddScoped<IDirectMessageBus, ServiceBusPublisher>();
builder.Services.AddScoped<WishlistAlertService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<IWishlistNotificationSender, HttpWishlistNotificationSender>((services, client) =>
{
    var address = services.GetRequiredService<IConfiguration>()["Services:Notifications"]
        ?? throw new InvalidOperationException("Services:Notifications is required for wishlist alerts.");
    client.BaseAddress = new Uri(address); client.Timeout = TimeSpan.FromSeconds(5);
});
//builder.Services.AddHostedService<WishlistNotificationDispatcher>();

builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<WriteDbContext>("crm-db", tags: ["ready"]);
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);

var app = builder.Build();
app.UseEsoftApiFoundation();

// Keep OpenAPI available for service discovery and the monitoring application.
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
