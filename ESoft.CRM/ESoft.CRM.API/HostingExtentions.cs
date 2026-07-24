using System.Reflection;
using ESoft.CRM.Application.Handlers;
using MediatR;

namespace ESoft.CRM.API
{
    public static class HostingExtentions
    {
        public static void ConfigurePerService(this IServiceCollection services)
        {
            //TODO: setup polly for retry policy
            services.AddHttpClient(
                "CRMSystem",
                client =>
                {
                    client.BaseAddress = new Uri("http://example-crm.com");
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(5));

            //Config mediatr
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(RegisterCustomerHandler).GetTypeInfo().Assembly));

            //Configure AutoMapper
            services.AddAutoMapper(typeof(Program));

        }
    }
}
