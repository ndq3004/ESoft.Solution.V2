using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using ESoft.Cart.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddEsoftStructuredLogging();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<ICartRepository, InMemoryCartRepository>();
builder.Services.AddHttpClient<ICartProductQuoteProvider, HttpCartProductQuoteProvider>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Services:Products"]
        ?? throw new InvalidOperationException("Services:Products is required."));
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<CartService>();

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
app.MapEsoftOperationalEndpoints();
app.Run();
