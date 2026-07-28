using Esoft.Core.Api;
using Esoft.Core.Security;
using ESoft.Identity.Application;
using ESoft.Identity.Domain;
using ESoft.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using ESoft.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddESoftServiceDefaults();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<IdentityDbContext>("identity-db", tags: ["ready"]);
builder.Services.AddEsoftApiFoundation(builder.Configuration);
builder.Services.AddEsoftSecurity(builder.Configuration);
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Identity")
        ?? "Server=(localdb)\\mssqllocaldb;Database=ESoftIdentity;Trusted_Connection=True;TrustServerCertificate=True"));
builder.Services.AddScoped<IExternalIdentityRepository, EfExternalIdentityRepository>();
builder.Services.AddScoped<IdentityMappingService>();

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
