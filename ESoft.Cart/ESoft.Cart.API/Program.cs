using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Cart.Application;
using ESoft.Cart.Domain;
using ESoft.Cart.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation();
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<ICartRepository, InMemoryCartRepository>();
builder.Services.AddScoped<CartService>();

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
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
