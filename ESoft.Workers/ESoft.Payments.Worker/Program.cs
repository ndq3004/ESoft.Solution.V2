using ESoft.Payments.Worker;
using ESoft.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
