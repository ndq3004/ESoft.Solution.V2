using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Orders.Application;
using ESoft.Orders.Domain;
using ESoft.Orders.Infrastructure;
using ESoft.Orders.Infrastructure.Consumers;
using ESoft.Orders.Infrastructure.Messaging;
using ESoft.Orders.Infrastructure.Persistence;
using ESoft.Orders.Infrastructure.Sagas;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation();
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<CreateOrderCommand>());
builder.Services.AddDbContext<OrdersDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Orders")
        ?? throw new InvalidOperationException("ConnectionStrings:Orders is required.")));
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<IOrderIntegrationEventPublisher, MassTransitOrderIntegrationEventPublisher>();

builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<CancelOrderConsumer>();
    config.AddConsumer<SendOrderNotificationConsumer>();
    config.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .RedisRepository(repository =>
        {
            var redis = builder.Configuration.GetSection("Redis");
            repository.DatabaseConfiguration(redis.GetValue("ConnectionString", "localhost:6379"));
            repository.KeyPrefix = redis.GetValue("KeyPrefix", "esoft:orders:saga:");
        });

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
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
