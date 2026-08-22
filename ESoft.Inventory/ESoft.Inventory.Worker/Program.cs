using ESoft.Inventory.Worker.Consumers;
using ESoft.Inventory.Worker.Domain;
using ESoft.Inventory.Worker.Infrastructure;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ESoft.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);
builder.AddESoftServiceDefaults();

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Inventory")
        ?? throw new InvalidOperationException("ConnectionStrings:Inventory is required.")));
builder.Services.AddScoped<IInventoryRepository, EfInventoryRepository>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<ReserveInventoryConsumer>();
    config.AddConsumer<ReleaseInventoryConsumer>();
    config.AddEntityFrameworkOutbox<InventoryDbContext>(outbox =>
    {
        outbox.UseSqlServer();
        outbox.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
    });
    config.AddConfigureEndpointsCallback((context, _, endpoint) =>
        endpoint.UseEntityFrameworkOutbox<InventoryDbContext>(context));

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
});

var host = builder.Build();
host.Run();
