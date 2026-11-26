using EbWeb.Models.Revisioni.Services.Application;
using EbWeb.Models.Revisioni.Options;
using EbWeb.Models.Common.Security;
using EbWeb.Models.Common.Services.Application;
using Microsoft.AspNetCore.Authorization;

namespace EbWeb.Configuration;

public static class RevisioniConfig
{
    public static IServiceCollection AddRevisioni(this IServiceCollection services, IConfiguration configuration, string sectionName, string policyName)
    {
        services.Configure<RevisioniOptions>(sectionName, configuration.GetSection(sectionName));

        // Registrazione dei servizi applicativi del modulo
        services.AddTransient<IRevisioneService, AdoNetRevisioneService>();
#pragma warning disable CA1416
        services.AddScoped<IUserService, UserService>();
#pragma warning restore CA1416

        // Registrazione dell'Handler associato al tipo di opzioni di questo modulo
        services.AddScoped<IAuthorizationHandler, AdGroupHandler<RevisioniOptions>>();

        // Append della Policy di sicurezza senza sovrascrivere le altre
        services.Configure<AuthorizationOptions>(options =>
        {
            options.AddPolicy(policyName, p =>
                p.RequireAuthenticatedUser().AddRequirements(new AdGroupRequirement(sectionName)));
        });

        return services;
    }
}