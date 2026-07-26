using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Search.Application;
using ESoft.Search.Domain;
using ESoft.Search.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddEsoftStructuredLogging();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<IProductSearchIndex, InMemoryProductSearchIndex>();
builder.Services.AddScoped<ProductSearchService>();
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
app.MapEsoftOperationalEndpoints();
app.Run();
