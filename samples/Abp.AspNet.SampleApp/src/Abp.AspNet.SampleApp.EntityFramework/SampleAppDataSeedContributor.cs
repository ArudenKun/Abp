using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;

namespace Abp.AspNet.SampleApp;

public class SampleAppDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IBookRepository _bookRepository;
    private readonly IAuthorRepository _authorRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly AbpIdentityOptions _identityOptions;
    private readonly ILogger<SampleAppDataSeedContributor> _logger;

    public SampleAppDataSeedContributor(
        IBookRepository bookRepository,
        IAuthorRepository authorRepository,
        IdentityRoleManager roleManager,
        IdentityUserManager userManager,
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionGrantRepository permissionGrantRepository,
        IOptions<AbpIdentityOptions> identityOptions,
        ILogger<SampleAppDataSeedContributor> logger
    )
    {
        _bookRepository = bookRepository;
        _authorRepository = authorRepository;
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
        var authors = await _authorRepository.GetListAsync();
        if (authors.Count == 0)
        {
            var robert = new Author(
                Guid.NewGuid(),
                "Robert C. Martin",
                new DateTime(1952, 12, 3),
                "Software engineer and author of Clean Code and Clean Architecture."
            );
            var frank = new Author(
                Guid.NewGuid(),
                "Frank Herbert",
                new DateTime(1920, 10, 8),
                "Science fiction author best known for Dune."
            );

            await _authorRepository.InsertAsync(robert, autoSave: true);
            await _authorRepository.InsertAsync(frank, autoSave: true);
            authors = new List<Author> { robert, frank };
            _logger.LogInformation("Seeded the sample database with 2 authors.");
        }

        var existingCount = (await _bookRepository.GetListAsync()).Count;
        if (existingCount == 0)
        {
            var robert = authors.First(author => author.Name == "Robert C. Martin");
            var frank = authors.First(author => author.Name == "Frank Herbert");

            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "Clean Architecture",
                    BookType.Fantastic,
                    new DateTime(2017, 9, 20),
                    42.50f,
                    robert.Id
                ),
                autoSave: true
            );

            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "Dune",
                    BookType.ScienceFiction,
                    new DateTime(1965, 8, 1),
                    19.90f,
                    frank.Id
                ),
                autoSave: true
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
