using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddHealthChecks();
builder.Services.AddCors(options => options.AddPolicy("WebClient", policy => policy
    .WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();
app.UseEsoftApiFoundation();
app.UseCors("WebClient");
app.UseAuthentication();
app.UseEsoftRateLimiting();
app.UseAuthorization();
app.MapESoftDefaultEndpoints();
app.MapReverseProxy();
app.Run();

public partial class Program;
