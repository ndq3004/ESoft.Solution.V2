using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Search.Application;
using ESoft.Search.Domain;
using ESoft.Search.Infrastructure;
using ESoft.ServiceDefaults;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<IProductSearchIndex, InMemoryProductSearchIndex>();
builder.Services.AddScoped<ProductSearchService>();
builder.Services.AddMassTransit(config =>
{
    config.AddProductCatalogSearchConsumers();
    config.AddConfigureEndpointsCallback((context, _, endpoint) =>
        endpoint.UseProductCatalogSearchEndpointPolicies(context));

    config.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("RabbitMq");
        cfg.Host(
            rabbit.GetValue("Host", "localhost"),
            rabbit.GetValue<ushort>("Port", 5672),
            "/",
            host =>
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
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
}
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseEsoftRateLimiting();
app.UseAuthorization();
app.MapControllers();
app.MapESoftDefaultEndpoints();
app.Run();
