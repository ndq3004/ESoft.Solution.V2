using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Notifications.Application;
using ESoft.Notifications.Domain;
using ESoft.Notifications.Infrastructure;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddSingleton<INotificationRepository, InMemoryNotificationRepository>();
builder.Services.AddSingleton<INotificationSender, DevelopmentNotificationSender>();
builder.Services.AddScoped<NotificationService>();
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
