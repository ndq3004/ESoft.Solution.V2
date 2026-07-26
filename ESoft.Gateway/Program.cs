using Esoft.Core.Api;
using Esoft.Core.Security;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddEsoftStructuredLogging();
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
app.UseAuthorization();
app.MapEsoftOperationalEndpoints();
app.MapReverseProxy();
app.Run();

public partial class Program;
