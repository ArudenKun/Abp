using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TemplateApp.Books;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;

namespace TemplateApp;

public class TemplatePrefixDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IBookRepository _bookRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly AbpIdentityOptions _identityOptions;
    private readonly ILogger<TemplatePrefixDataSeedContributor> _logger;

    public TemplatePrefixDataSeedContributor(
        IBookRepository bookRepository,
        IdentityRoleManager roleManager,
        IdentityUserManager userManager,
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionGrantRepository permissionGrantRepository,
        IOptions<AbpIdentityOptions> identityOptions,
        ILogger<TemplatePrefixDataSeedContributor> logger
    )
    {
        _bookRepository = bookRepository;
        _roleManager = roleManager;
        _userManager = userManager;
        _permissionDefinitionManager = permissionDefinitionManager;
        _permissionGrantRepository = permissionGrantRepository;
        _identityOptions = identityOptions.Value;
        _logger = logger;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await SeedBooksAsync();
        await SeedIdentityAsync();
    }

    protected virtual async Task SeedBooksAsync()
    {
        var existingCount = (await _bookRepository.GetListAsync()).Count;
        if (existingCount == 0)
        {
            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "Clean Architecture",
                    BookType.Classic,
                    new DateTime(2017, 9, 20),
                    42.50f,
                    "Robert C. Martin"
                )
            );

            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "Dune",
                    BookType.ScienceFiction,
                    new DateTime(1965, 8, 1),
                    19.90f,
                    "Frank Herbert"
                )
            );

            _logger.LogInformation("Seeded the sample database with 2 books.");
        }
        else
        {
            _logger.LogInformation("Sample database already contains {Count} books.", existingCount);
        }
    }

    protected virtual async Task SeedIdentityAsync()
    {
        const string adminRoleName = "admin";
        const string adminPassword = "1q2w3E*";

        var adminRole = await _roleManager.FindByNameAsync(adminRoleName);
        if (adminRole == null)
        {
            adminRole = new IdentityRole(Guid.NewGuid(), adminRoleName)
            {
                IsStatic = true
            };

            EnsureSucceeded(
                await _roleManager.CreateAsync(adminRole),
                "create admin role"
            );
            _logger.LogInformation("Seeded admin role.");
        }

        var adminUser = await _userManager.FindByNameAsync(_identityOptions.AdminUserName);
        if (adminUser == null)
        {
            adminUser = new IdentityUser(
                Guid.NewGuid(),
                _identityOptions.AdminUserName,
                _identityOptions.AdminEmail
            )
            {
                Name = "System",
                Surname = "Administrator"
            };

            EnsureSucceeded(
                await _userManager.CreateAsync(adminUser, adminPassword),
                "create admin user"
            );
            EnsureSucceeded(
                await _userManager.SetLockoutEnabledAsync(adminUser.Id, true),
                "enable lockout for admin user"
            );
            _logger.LogInformation("Seeded default admin user '{UserName}'.", adminUser.UserName);
        }

        if (!await _userManager.IsInRoleAsync(adminUser.Id, adminRoleName))
        {
            EnsureSucceeded(
                await _userManager.AddToRoleAsync(adminUser.Id, adminRoleName),
                "assign admin role"
            );
        }

        var permissions = await _permissionDefinitionManager.GetPermissionsAsync();
        var existingGrants = await _permissionGrantRepository.GetListAsync("R", adminRoleName);
        var existingNames = new HashSet<string>(
            existingGrants.Select(grant => grant.Name),
            StringComparer.Ordinal
        );

        foreach (var permission in permissions)
        {
            if (existingNames.Contains(permission.Name))
            {
                continue;
            }

            await _permissionGrantRepository.InsertAsync(
                new PermissionGrant(
                    Guid.NewGuid(),
                    permission.Name,
                    "R",
                    adminRoleName
                )
            );
        }

        _logger.LogInformation("Granted all defined permissions to the admin role.");
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = result.Errors != null && result.Errors.Any()
                ? string.Join(" ", result.Errors)
                : "Unknown identity error.";
            throw new AbpException($"Failed to {operation}: {errors}");
        }
    }
}
