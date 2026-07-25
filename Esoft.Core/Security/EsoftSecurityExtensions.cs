using ESoft.Authorization.Abstractions;
using ESoft.Authorization.Local;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Esoft.Core.Security;

public static class EsoftSecurityExtensions
{
    public static IServiceCollection AddEsoftSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Authentication");
        var authority = section["Authority"]
            ?? "https://login.microsoftonline.com/replace-with-external-tenant-id/v2.0";
        var audience = section["Audience"] ?? "api://replace-with-esoft-api-client-id";

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentPrincipal, HttpCurrentPrincipal>();
        services.AddSingleton<IPrincipalContextFactory, ClaimsPrincipalContextFactory>();
        services.AddSingleton(new LocalAuthorizationOptions
        {
            PolicyVersion = configuration["Authorization:PolicyVersion"]
                ?? LocalAuthorizationOptions.DefaultPolicyVersion
        });
        services.AddSingleton<IAuthorizationDecisionService, LocalAuthorizationDecisionService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authority;
                options.Audience = audience;
                options.RequireHttpsMetadata = section.GetValue("RequireHttpsMetadata", true);
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = section["Issuer"] ?? authority.TrimEnd('/'),
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(section.GetValue("ClockSkewSeconds", 60)),
                    NameClaimType = "name",
                    RoleClaimType = EsoftClaims.Role
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            AddAction(options, EsoftPolicies.OrdersCreate, AuthorizationActions.Orders.Create);
            AddAction(options, EsoftPolicies.CartManageOwn, AuthorizationActions.Carts.Modify);
            AddAction(options, EsoftPolicies.CustomersManageOwn, AuthorizationActions.Customers.Create);
            AddAction(options, EsoftPolicies.CatalogManage, AuthorizationActions.Catalog.Manage);
            AddAction(options, EsoftPolicies.PromotionsManage, AuthorizationActions.Promotions.Manage);
            AddAction(options, EsoftPolicies.NotificationsManage, AuthorizationActions.Notifications.Send);
            AddAction(options, EsoftPolicies.UploadsManage, AuthorizationActions.Uploads.Create);
            AddAction(options, EsoftPolicies.OrdersRead, AuthorizationActions.Orders.Read);
            AddAction(options, EsoftPolicies.NotificationsRead, AuthorizationActions.Notifications.Read);
        });
        services.AddSingleton<IAuthorizationHandler, AuthorizationActionHandler>();
        return services;
    }

    private static void AddAction(
        AuthorizationOptions options,
        string policy,
        string action) =>
        options.AddPolicy(policy, builder =>
            builder.RequireAuthenticatedUser().AddRequirements(new AuthorizationActionRequirement(action)));
}
