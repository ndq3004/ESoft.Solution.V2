using ESoft.Shippings.Worker.Consumers;
using ESoft.Shippings.Worker.Domain;
using ESoft.Shippings.Worker.Infrastructure;
using MassTransit;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddSingleton<IShipmentRepository, InMemoryShipmentRepository>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<ShipOrderConsumer>();

    config.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(rabbit.GetValue("Host", "localhost"), "/", host =>
        {
            host.Username(rabbit.GetValue("Username", "guest")!);
            host.Password(rabbit.GetValue("Password", "guest")!);
        });

        cfg.ConfigureEndpoints(context);
    });
});

var host = builder.Build();
host.Run();
