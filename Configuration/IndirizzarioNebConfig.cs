using EbWeb.Models.Common.Security;
using EbWeb.Models.Common.Services.Application;
using EbWeb.Models.IndirizzarioNeb.Options;
using EbWeb.Models.IndirizzarioNeb.Services.Application;
using EbWeb.Models.IndirizzarioNeb.Services.Infrastructure;
using EbWeb.Models.Services.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EbWeb.Configuration;

public static class IndirizzarioNebConfig
{
    public static IServiceCollection AddIndirizzarioNeb(this IServiceCollection services, IConfiguration configuration, string sectionName, string policyName)
    {
        services.Configure<IndirizzarioNebOptions>(sectionName, configuration.GetSection(sectionName));

        // Registrazione del DbContext isolato con i suoi Interceptor
        services.AddDbContext<IndirizzarioNebDbContext>((serviceProvider, options) =>
        {
            var httpContextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
            options.UseSqlServer(configuration.GetConnectionString("Indirizzario_Neb"))
                .AddInterceptors(new AuditUserInterceptor(httpContextAccessor));
        });

        // Registrazione dei servizi applicativi del modulo
        services.AddTransient<IIndirizzarioNebService, EFCoreIndirizzarioNebService>();
#pragma warning disable CA1416
        services.AddScoped<IUserService, UserService>();
#pragma warning restore CA1416
        services.AddScoped<AddressDictionaryNormalizer>();

        // Registrazione dell'Handler associato al tipo di opzioni di questo modulo
        services.AddScoped<IAuthorizationHandler, AdGroupHandler<IndirizzarioNebOptions>>();

        // Append della Policy di sicurezza senza sovrascrivere le altre
        services.Configure<AuthorizationOptions>(options =>
        {
            options.AddPolicy(policyName, p =>
                p.RequireAuthenticatedUser().AddRequirements(new AdGroupRequirement(sectionName)));
        });

        return services;
    }
}