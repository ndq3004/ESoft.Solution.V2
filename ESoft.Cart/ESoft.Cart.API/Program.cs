using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using ESoft.Cart.Infrastructure;
using ESoft.Cart.Infrastructure.Persistence;
using ESoft.ServiceDefaults;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options => options.AddPolicy("LocalWeb", policy => policy
    .WithOrigins("http://127.0.0.1:5173", "http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddHealthChecks().AddDbContextCheck<CartDbContext>("cart-db", tags: ["ready"]);
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddDbContext<CartDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Cart")
        ?? throw new InvalidOperationException("ConnectionStrings:Cart is required.")));
builder.Services.AddScoped<ICartRepository, EfCartRepository>();
builder.Services.AddSingleton<InMemoryGuestCartStore>();
builder.Services.AddHttpClient<ICartProductQuoteProvider, HttpCartProductQuoteProvider>(client =>
{
    client.BaseAddress = builder.Configuration.GetESoftServiceUri("Products");
});
builder.Services.AddScoped<CartService>();

var app = builder.Build();
app.UseEsoftApiFoundation();
if (app.Environment.IsDevelopment())
    app.UseCors("LocalWeb");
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
