using System;
using System.IO;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Owin.Security.DataProtection;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Caching;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Modularity;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity.Owin;

[DependsOn(
    typeof(AbpAspNetIdentityModule),
    typeof(AbpAspNetOwinModule)
)]
public class AbpAspNetIdentityOwinModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddTransient<IdentityLogInManager>();
        context.Services.TryAddTransient<IIdentityEmailSender, AbpIdentityEmailSender>();
        context.Services.TryAddTransient<IdentitySignInManager>(serviceProvider =>
        {
            var owinContext = serviceProvider
                .GetRequiredService<IOwinContextAccessor>()
                .Context;

            if (owinContext == null)
            {
                throw new AbpException(
                    "There is no active OWIN context. IdentitySignInManager can only be resolved during an OWIN request."
                );
            }

            var sessionManager =
                serviceProvider.GetService<IIdentitySessionRepository>() != null
                    ? serviceProvider.GetService<IdentitySessionManager>()
                    : null;

            return new IdentitySignInManager(
                serviceProvider.GetRequiredService<IdentityUserManager>(),
                owinContext.Authentication,
                sessionManager,
                serviceProvider.GetService<IdentitySecurityLogManager>(),
                serviceProvider.GetService<Volo.Abp.AspNetCore.WebClientInfo.IWebClientInfoProvider>(),
                serviceProvider.GetService<Volo.Abp.Security.Claims.ICurrentPrincipalAccessor>()
            );
        });

        context.Services.Replace(
            ServiceDescriptor.Transient<IdentityUserManager>(serviceProvider =>
            {
                var manager = new IdentityUserManager(
                    serviceProvider.GetRequiredService<IdentityUserStore>(),
                    serviceProvider.GetRequiredService<IOptions<AbpIdentityOptions>>(),
                    serviceProvider.GetRequiredService<
                        IDistributedCache<AbpDynamicClaimCacheItem>
                    >(),
                    serviceProvider.GetService<IOrganizationUnitRepository>(),
                    serviceProvider.GetService<
                        IRepository<IdentityUserOrganizationUnit>
                    >(),
                    serviceProvider.GetService<IUnitOfWorkManager>(),
                    serviceProvider.GetService<ICurrentTenant>()
                );

                var emailOptions = serviceProvider
                    .GetRequiredService<IOptions<AbpIdentityEmailOptions>>()
                    .Value;
                var protector = new DpapiDataProtectionProvider("Volo.Abp.Identity")
                    .Create("Tokens");
                manager.UserTokenProvider = new DataProtectorTokenProvider<IdentityUser, Guid>(
                    protector
                )
                {
                    TokenLifespan = emailOptions.EmailConfirmationTokenLifespan
                };
                manager.RegisterTwoFactorProvider(
                    "Email",
                    new EmailTokenProvider<IdentityUser, Guid>()
                );

                return manager;
            })
        );

        context.Services
            .AddOptions<AbpIdentityEmailOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                options.UseFileDelivery = AbpAspNetHostEnvironment.IsDevelopment();
                options.FileDirectory = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "App_Data",
                    "Emails"
                );

                options.FromAddress =
                    configuration["Settings:Abp.Mailing.DefaultFromAddress"]
                    ?? "noreply@localhost";
                options.FromDisplayName =
                    configuration["Settings:Abp.Mailing.DefaultFromDisplayName"]
                    ?? "ABP Application";
                options.SmtpHost = configuration["Settings:Abp.Mailing.Smtp.Host"] ?? string.Empty;

                if (int.TryParse(
                        configuration["Settings:Abp.Mailing.Smtp.Port"],
                        out var smtpPort
                    ))
                {
                    options.SmtpPort = smtpPort;
                }

                options.SmtpUserName =
                    configuration["Settings:Abp.Mailing.Smtp.UserName"] ?? string.Empty;
                options.SmtpPassword =
                    configuration["Settings:Abp.Mailing.Smtp.Password"] ?? string.Empty;

                if (bool.TryParse(
                        configuration["Settings:Abp.Mailing.Smtp.EnableSsl"],
                        out var enableSsl
                    ))
                {
                    options.EnableSsl = enableSsl;
                }

                if (bool.TryParse(
                        configuration["Settings:Abp.Mailing.Smtp.UseDefaultCredentials"],
                        out var useDefaultCredentials
                    ))
                {
                    options.UseDefaultCredentials = useDefaultCredentials;
                }
            });
    }
}
