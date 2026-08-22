using ESoft.Shippings.Worker.Consumers;
using ESoft.Shippings.Worker.Domain;
using ESoft.Shippings.Worker.Infrastructure;
using ESoft.Shippings.Worker.Application;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ESoft.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);
builder.AddESoftServiceDefaults();

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddDbContext<ShippingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Shipping")
        ?? throw new InvalidOperationException("ConnectionStrings:Shipping is required.")));
builder.Services.AddScoped<IShipmentRepository, EfShipmentRepository>();
builder.Services.AddOptions<ShippingDemoOptions>().Bind(builder.Configuration.GetSection("Demo:Shipping"));
builder.Services.AddSingleton<IShippingCarrierAdapter, DeterministicShippingCarrierAdapter>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<ShipOrderConsumer>();
    config.AddEntityFrameworkOutbox<ShippingDbContext>(outbox =>
    {
        outbox.UseSqlServer();
        outbox.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
    });
    config.AddConfigureEndpointsCallback((context, _, endpoint) =>
        endpoint.UseEntityFrameworkOutbox<ShippingDbContext>(context));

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
