using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Products.Application;
using ESoft.Products.Application.Availability;
using ESoft.Products.Application.Products;
using ESoft.Products.Application.Taxonomy;
using ESoft.Products.Domain;
using ESoft.Products.Infrastructure.Auditing;
using ESoft.Products.Infrastructure.Messaging;
using ESoft.Products.Infrastructure.Persistence;
using ESoft.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();

// Add services to the container.

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    options.CustomSchemaIds(type => (type.FullName ?? type.Name).Replace('+', '.')));
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ProductsDbContext>("products-db", tags: ["ready"]);
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddDbContext<ProductsDbContext>((services, options) =>
{
    var productsConnection = services.GetRequiredService<IConfiguration>().GetConnectionString("Products")
        ?? throw new InvalidOperationException(
            "ConnectionStrings:Products is required when catalog storage is accessed.");
    options.UseSqlServer(productsConnection);
});
builder.Services.AddScoped<EfProductRepository>();
builder.Services.AddScoped<IProductRepository>(services => services.GetRequiredService<EfProductRepository>());
builder.Services.AddScoped<ILegacyProductQueryRepository>(services => services.GetRequiredService<EfProductRepository>());
builder.Services.AddScoped<IPublicProductQueryRepository>(services => services.GetRequiredService<EfProductRepository>());
builder.Services.AddScoped<ICatalogTaxonomyRepository, EfCatalogTaxonomyRepository>();
builder.Services.AddScoped<IProductCommandReceiptStore, EfProductCommandReceiptStore>();
builder.Services.AddScoped<ICatalogUnitOfWork, EfCatalogUnitOfWork>();
builder.Services.AddScoped<ICatalogAuditWriter, EfCatalogAuditWriter>();
builder.Services.AddScoped<ICatalogIntegrationEventPublisher, CatalogIntegrationEventPublisher>();
builder.Services.AddScoped<CatalogSeeder>();
builder.Services.AddScoped<OpenSearchCatalogSeedIndexer>();
builder.Services.AddScoped<ProductCommandHandlers>();
builder.Services.AddScoped<TaxonomyCommandHandlers>();
builder.Services.AddScoped<AvailabilityProjectionService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<CatalogAvailabilityOptions>()
    .Bind(builder.Configuration.GetSection(CatalogAvailabilityOptions.SectionName))
    .Validate(
        options => options.MaximumAge >= CatalogAvailabilityOptions.MinimumAge &&
                   options.MaximumAge <= CatalogAvailabilityOptions.MaximumAllowedAge,
        "CatalogAvailability:MaximumAge must be between 00:01:00 and 01:00:00.")
    .ValidateOnStart();
var messagingTransport = builder.Configuration["Messaging:Transport"] ?? "RabbitMq";
var useInMemoryTestTransport =
    messagingTransport.Equals("InMemory", StringComparison.OrdinalIgnoreCase) &&
    builder.Environment.IsEnvironment("Testing");
if (!useInMemoryTestTransport &&
    !messagingTransport.Equals("RabbitMq", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException(
        "Messaging:Transport must be RabbitMq, or InMemory in the Testing environment.");
builder.Services.AddMassTransit(config =>
{
    config.AddConsumer<VariantAvailabilityChangedConsumer>();
    if (!useInMemoryTestTransport)
    {
        config.AddEntityFrameworkOutbox<ProductsDbContext>(outbox =>
        {
            outbox.UseSqlServer();
            outbox.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
            outbox.UseBusOutbox();
        });
    }

    if (useInMemoryTestTransport)
    {
        config.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
    }
    else
    {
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
    }
    if (!useInMemoryTestTransport)
        config.AddConfigureEndpointsCallback((context, _, endpoint) =>
            endpoint.UseEntityFrameworkOutbox<ProductsDbContext>(context));
});
builder.Services.AddScoped(services => new PublicProductQueryService(
    services.GetRequiredService<IPublicProductQueryRepository>(),
    services.GetRequiredService<IOptions<CatalogAvailabilityOptions>>().Value.MaximumAge));

var app = builder.Build();
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("CatalogSeed:Enabled"))
{
    await using var seedScope = app.Services.CreateAsyncScope();
    await seedScope.ServiceProvider.GetRequiredService<CatalogSeeder>()
        .SeedAsync(app.Lifetime.ApplicationStopping);
    await seedScope.ServiceProvider.GetRequiredService<OpenSearchCatalogSeedIndexer>()
        .TryIndexAsync(app.Lifetime.ApplicationStopping);
}
// Keep OpenAPI available for service discovery and the monitoring application.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseEsoftApiFoundation();


app.UseHttpsRedirection();
app.UseAuthentication();
app.UseEsoftRateLimiting();
app.UseAuthorization();

app.MapControllers();
app.MapESoftDefaultEndpoints();

app.Run();

public partial class Program;
