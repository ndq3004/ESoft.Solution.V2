using ESoft.Inventory.Worker.Consumers;
using ESoft.Inventory.Worker.Domain;
using ESoft.Inventory.Worker.Infrastructure;
using MassTransit;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddSingleton<IInventoryRepository, InMemoryInventoryRepository>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<ReserveInventoryConsumer>();
    config.AddConsumer<ReleaseInventoryConsumer>();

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
