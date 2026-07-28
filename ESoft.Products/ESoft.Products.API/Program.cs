using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Products.Application;
using ESoft.Products.Domain;
using ESoft.Products.Infrastructure;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
builder.Services.AddScoped<ProductCatalogService>();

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

public partial class Program;
