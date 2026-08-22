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
    options.UseSqlServer(builder
                            .Configuration
                            .GetConnectionString("CRM")
                            ?? builder.Configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("ConnectionStrings:CRM is required.")));
                            //.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)); // read-only

//builder.Services.AddDbContext<ReadDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultReadConnection")));

builder.Services.AddMassTransit(config => {
    // configure host
    config.UsingRabbitMq((ctx, cfg) => {
        cfg.ConfigureEndpoints(ctx);
        cfg.Host("host-name", h =>
        {
            h.Username("");
            h.Password("");
        });

        // If this is consumer or bg service
        //cfg.ReceiveEndpoint("new-registered-customer", h => h.ConfigureConsumer<Handler>(ctx);
    });
});

// Add common

// Add independent services
builder.Services.AddSingleton<ICRMServiceClient, CRMServiceClient>();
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
