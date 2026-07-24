using ESoft.Payments.Service.Consumers;
using ESoft.Payments.Service.Domain;
using ESoft.Payments.Service.Infrastructure;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddDbContext<PaymentsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Payments")
        ?? throw new InvalidOperationException("ConnectionStrings:Payments is required.")));
builder.Services.AddScoped<IPaymentRepository, EfPaymentRepository>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<ChargePaymentConsumer>();
    config.AddConsumer<RefundPaymentConsumer>();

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
