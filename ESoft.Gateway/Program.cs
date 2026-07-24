using Esoft.Core.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEsoftApiFoundation();
builder.Services.AddHealthChecks();
builder.Services.AddCors(options => options.AddPolicy("WebClient", policy => policy
    .WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();
app.UseEsoftApiFoundation();
app.UseCors("WebClient");
app.MapHealthChecks("/health");
app.MapReverseProxy();
app.Run();

public partial class Program;
