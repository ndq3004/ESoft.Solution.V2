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
        var authorizationSection = configuration.GetSection("Authorization");
        var authorizationMode = authorizationSection["Mode"] ?? AuthorizationModes.Local;

        if (authorizationMode.Equals(AuthorizationModes.Remote, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "Authorization:Mode is Remote, but no remote policy-engine adapter is installed. "
                + "Select and configure OPA, OpenFGA, Cedar, or another adapter before enabling Remote mode.");
        if (!authorizationMode.Equals(AuthorizationModes.Local, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Unsupported Authorization:Mode '{authorizationMode}'. Use Local or Remote.");

        var cacheDurationSeconds = Math.Clamp(
            authorizationSection.GetValue("CacheDurationSeconds", 0),
            0,
            60);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentPrincipal, HttpCurrentPrincipal>();
        services.AddSingleton<IPrincipalContextFactory, ClaimsPrincipalContextFactory>();
        services.AddSingleton(new LocalAuthorizationOptions
        {
            PolicyVersion = authorizationSection["PolicyVersion"]
                ?? LocalAuthorizationOptions.DefaultPolicyVersion,
            CacheDuration = TimeSpan.FromSeconds(cacheDurationSeconds)
        });
        services.AddSingleton<LocalAuthorizationDecisionService>();
        services.AddSingleton<IAuthorizationCacheKeyFactory, AuthorizationCacheKeyFactory>();
        services.AddSingleton<IAuthorizationDecisionService, CachingAuthorizationDecisionService>();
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
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        if (!string.IsNullOrWhiteSpace(accessToken)
                            && context.HttpContext.Request.Path.StartsWithSegments("/chatHub"))
                            context.Token = accessToken;

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            AddAction(options, EsoftPolicies.OrdersCreate, AuthorizationActions.Orders.Create);
            AddAction(options, EsoftPolicies.CartRead, AuthorizationActions.Carts.Read);
            AddAction(options, EsoftPolicies.CartModify, AuthorizationActions.Carts.Modify);
            AddAction(options, EsoftPolicies.CartManageOwn, AuthorizationActions.Carts.Modify);
            AddAction(options, EsoftPolicies.CustomersCreate, AuthorizationActions.Customers.Create);
            AddAction(options, EsoftPolicies.CustomersRead, AuthorizationActions.Customers.Read);
            AddAction(options, EsoftPolicies.CustomersUpdate, AuthorizationActions.Customers.Update);
            AddAction(options, EsoftPolicies.CustomersManageOwn, AuthorizationActions.Customers.Create);
            AddAction(options, EsoftPolicies.CatalogIndex, AuthorizationActions.Catalog.Index);
            AddAction(options, EsoftPolicies.CatalogManage, AuthorizationActions.Catalog.Manage);
            AddAction(options, EsoftPolicies.PromotionsManage, AuthorizationActions.Promotions.Manage);
            AddAction(options, EsoftPolicies.NotificationsManage, AuthorizationActions.Notifications.Send);
            AddAction(options, EsoftPolicies.UploadsManage, AuthorizationActions.Uploads.Create);
            AddAction(options, EsoftPolicies.UploadsRead, AuthorizationActions.Uploads.Read);
            AddAction(options, EsoftPolicies.UploadsCreate, AuthorizationActions.Uploads.Create);
            AddAction(options, EsoftPolicies.RealtimeConnect, AuthorizationActions.Realtime.Connect);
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
