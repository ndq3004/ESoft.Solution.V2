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
            AddPermission(options, EsoftPolicies.OrdersCreate, EsoftPermissions.OrdersCreate);
            AddPermission(options, EsoftPolicies.CartManageOwn, EsoftPermissions.CartManageOwn);
            AddPermission(options, EsoftPolicies.CustomersManageOwn, EsoftPermissions.CustomersManageOwn);
            AddPermission(options, EsoftPolicies.CatalogManage, EsoftPermissions.CatalogManage);
            AddPermission(options, EsoftPolicies.PromotionsManage, EsoftPermissions.PromotionsManage);
            AddPermission(options, EsoftPolicies.NotificationsManage, EsoftPermissions.NotificationsManage);
            AddPermission(options, EsoftPolicies.UploadsManage, EsoftPermissions.UploadsManage);
            options.AddPolicy(EsoftPolicies.OrdersRead, policy =>
                policy.RequireAuthenticatedUser().AddRequirements(new CustomerOwnerRequirement()));
            options.AddPolicy(EsoftPolicies.NotificationsRead, policy =>
                policy.RequireAssertion(context =>
                    context.User.HasClaim(EsoftClaims.Permission, EsoftPermissions.NotificationsReadOwn)
                    || context.User.HasClaim(EsoftClaims.Permission, EsoftPermissions.NotificationsManage)
                    || context.User.IsInRole(EsoftRoles.Administrator)));
        });
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IAuthorizationHandler, CustomerOwnerAuthorizationHandler>();
        return services;
    }

    private static void AddPermission(
        AuthorizationOptions options,
        string policy,
        string permission) =>
        options.AddPolicy(policy, builder =>
            builder.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(permission)));
}
