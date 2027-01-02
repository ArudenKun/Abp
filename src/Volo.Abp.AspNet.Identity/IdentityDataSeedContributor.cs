using System;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.Identity;

public class IdentityDataSeedResult
{
    public bool CreatedAdminUser { get; set; }

    public bool CreatedAdminRole { get; set; }
}

public interface IIdentityDataSeeder
{
    Task<IdentityDataSeedResult> SeedAsync(
        string adminEmail,
        string adminPassword,
        Guid? tenantId = null,
        string? adminUserName = null
    );
}

public class IdentityDataSeeder : IIdentityDataSeeder, ITransientDependency
{
    protected IGuidGenerator GuidGenerator { get; }
    protected IIdentityRoleRepository RoleRepository { get; }
    protected IIdentityUserRepository UserRepository { get; }
    protected IdentityUserManager UserManager { get; }
    protected IdentityRoleManager RoleManager { get; }
    protected ICurrentTenant CurrentTenant { get; }

    public IdentityDataSeeder(
        IGuidGenerator guidGenerator,
        IIdentityRoleRepository roleRepository,
        IIdentityUserRepository userRepository,
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        ICurrentTenant currentTenant
    )
    {
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        RoleRepository = Check.NotNull(roleRepository, nameof(roleRepository));
        UserRepository = Check.NotNull(userRepository, nameof(userRepository));
        UserManager = Check.NotNull(userManager, nameof(userManager));
        RoleManager = Check.NotNull(roleManager, nameof(roleManager));
        CurrentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
    }

    public virtual async Task<IdentityDataSeedResult> SeedAsync(
        string adminEmail,
        string adminPassword,
        Guid? tenantId = null,
        string? adminUserName = null
    )
    {
        Check.NotNullOrWhiteSpace(adminEmail, nameof(adminEmail));
        Check.NotNullOrWhiteSpace(adminPassword, nameof(adminPassword));

        using (CurrentTenant.Change(tenantId))
        {
            var result = new IdentityDataSeedResult();

            if (string.IsNullOrWhiteSpace(adminUserName))
            {
                adminUserName = IdentityDataSeedContributor.AdminUserNameDefaultValue;
            }

            var adminUser = await UserRepository.FindByNormalizedUserNameAsync(
                IdentityUser.Normalize(adminUserName!)
            );

            if (adminUser != null)
            {
                return result;
            }

            adminUser = new IdentityUser(
                GuidGenerator.Create(),
                adminUserName!,
                adminEmail,
                tenantId
            )
            {
                Name = adminUserName!
            };

            CheckErrors(await UserManager.CreateAsync(adminUser, adminPassword));
            CheckErrors(await UserManager.SetLockoutEnabledAsync(adminUser.Id, true));
            result.CreatedAdminUser = true;

            const string adminRoleName = "admin";
            var adminRole = await RoleRepository.FindByNormalizedNameAsync(
                IdentityUser.Normalize(adminRoleName)
            );

            if (adminRole == null)
            {
                adminRole = new IdentityRole(
                    GuidGenerator.Create(),
                    adminRoleName,
                    tenantId
                )
                {
                    IsStatic = true,
                    IsPublic = true
                };

                CheckErrors(await RoleManager.CreateAsync(adminRole));
                result.CreatedAdminRole = true;
            }

            CheckErrors(await UserManager.AddToRoleAsync(adminUser.Id, adminRoleName));

            return result;
        }
    }

    protected static void CheckErrors(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = result.Errors != null && System.Linq.Enumerable.Any(result.Errors)
            ? string.Join(" ", result.Errors)
            : "Identity operation failed.";

        throw new UserFriendlyException(errors);
    }
}

public class IdentityDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    public const string AdminEmailPropertyName = "AdminEmail";
    public const string AdminEmailDefaultValue = "admin@abp.io";

    public const string AdminUserNamePropertyName = "AdminUserName";
    public const string AdminUserNameDefaultValue = "admin";

    public const string AdminPasswordPropertyName = "AdminPassword";
    public const string AdminPasswordDefaultValue = "1q2w3E*";

    protected IIdentityDataSeeder IdentityDataSeeder { get; }

    public IdentityDataSeedContributor(IIdentityDataSeeder identityDataSeeder)
    {
        IdentityDataSeeder = Check.NotNull(identityDataSeeder, nameof(identityDataSeeder));
    }

    public virtual Task SeedAsync(DataSeedContext context)
    {
        return IdentityDataSeeder.SeedAsync(
            context?[AdminEmailPropertyName] as string ?? AdminEmailDefaultValue,
            context?[AdminPasswordPropertyName] as string ?? AdminPasswordDefaultValue,
            context?.TenantId,
            context?[AdminUserNamePropertyName] as string
        );
    }
}
