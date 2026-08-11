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
builder.Services.AddCors(options => options.AddPolicy("LocalWeb", policy => policy
    .WithOrigins("http://127.0.0.1:5173", "http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddOptions<OpenSearchOptions>()
    .Bind(builder.Configuration.GetSection(OpenSearchOptions.SectionName));
builder.Services.AddHttpClient<OpenSearchProductSearchIndex>((services, client) =>
{
    var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenSearchOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<IProductSearchIndex>(services => services.GetRequiredService<OpenSearchProductSearchIndex>());
builder.Services.AddScoped<ProductSearchService>();
builder.Services.AddHttpClient<HttpCatalogRebuildSource>(client =>
{
    var productsUrl = builder.Configuration["Services:Products"]
        ?? throw new InvalidOperationException("Services:Products is required for Search rebuild.");
    client.BaseAddress = new Uri(productsUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<ESoft.Search.Application.ICatalogRebuildSource>(services => services.GetRequiredService<HttpCatalogRebuildSource>());
builder.Services.AddScoped<ESoft.Search.Application.CatalogRebuildService>();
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
    app.UseCors("LocalWeb");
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
