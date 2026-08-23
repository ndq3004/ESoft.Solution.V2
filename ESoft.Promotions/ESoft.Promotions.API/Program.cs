using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Promotions.Application;
using ESoft.Promotions.Domain;
using ESoft.Promotions.Infrastructure;
using Microsoft.EntityFrameworkCore;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<IPromotionRepository, InMemoryPromotionRepository>();
if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddDbContext<PromotionDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("Promotions") ?? throw new InvalidOperationException("ConnectionStrings:Promotions is required.")));
    builder.Services.AddScoped<IPromotionRepository, EfPromotionRepository>();
}
builder.Services.AddScoped<PromotionService>();
var app = builder.Build();
app.UseEsoftApiFoundation();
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
