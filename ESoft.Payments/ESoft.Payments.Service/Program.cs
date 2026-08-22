using ESoft.Payments.Service.Consumers;
using ESoft.Payments.Service.Domain;
using ESoft.Payments.Service.Infrastructure;
using ESoft.Payments.Service.Application;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ESoft.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);
builder.AddESoftServiceDefaults();

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddDbContext<PaymentsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Payments")
        ?? throw new InvalidOperationException("ConnectionStrings:Payments is required.")));
builder.Services.AddScoped<IPaymentRepository, EfPaymentRepository>();
builder.Services.AddOptions<PaymentDemoOptions>().Bind(builder.Configuration.GetSection("Demo:Payment"));
builder.Services.AddSingleton<IPaymentAuthorizationAdapter, DeterministicPaymentAuthorizationAdapter>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<ChargePaymentConsumer>();
    config.AddConsumer<RefundPaymentConsumer>();
    config.AddEntityFrameworkOutbox<PaymentsDbContext>(outbox =>
    {
        outbox.UseSqlServer();
        outbox.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
    });
    config.AddConfigureEndpointsCallback((context, _, endpoint) =>
        endpoint.UseEntityFrameworkOutbox<PaymentsDbContext>(context));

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
