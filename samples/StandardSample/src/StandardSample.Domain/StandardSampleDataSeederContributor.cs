using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StandardSample.Authors;
using StandardSample.Books;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;

namespace StandardSample;

public class StandardSampleDataSeederContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IRepository<Book, Guid> _bookRepository;
    private readonly IRepository<Author, Guid> _authorRepository;
    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly AbpIdentityOptions _identityOptions;
    private readonly ILogger<StandardSampleDataSeederContributor> _logger;

    public StandardSampleDataSeederContributor(
        IRepository<Book, Guid> bookRepository,
        IRepository<Author, Guid> authorRepository,
        IdentityRoleManager roleManager,
        IdentityUserManager userManager,
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionGrantRepository permissionGrantRepository,
        IOptions<AbpIdentityOptions> identityOptions,
        ILogger<StandardSampleDataSeederContributor> logger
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
        var georgeOrwell = await GetOrCreateAuthorAsync(
            "George Orwell",
            new DateTime(1903, 6, 25),
            "English novelist, essayist, journalist and critic.");
        var douglasAdams = await GetOrCreateAuthorAsync(
            "Douglas Adams",
            new DateTime(1952, 3, 11),
            "English author, humorist, and screenwriter.");

        if (await _bookRepository.GetCountAsync() <= 0)
        {
            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "1984",
                    BookType.Dystopia,
                    new DateTime(1949, 6, 8),
                    19.84f,
                    georgeOrwell.Id
                ),
                autoSave: true
            );

            await _bookRepository.InsertAsync(
                new Book(
                    Guid.NewGuid(),
                    "The Hitchhiker's Guide to the Galaxy",
                    BookType.ScienceFiction,
                    new DateTime(1995, 9, 27),
                    42.0f,
                    douglasAdams.Id
                ),
                autoSave: true
            );
        }
    }

    private async Task<Author> GetOrCreateAuthorAsync(
        string name,
        DateTime birthDate,
        string shortBio)
    {
        var author = await _authorRepository.FindAsync(x => x.Name == name);
        if (author != null)
        {
            return author;
        }

        return await _authorRepository.InsertAsync(
            new Author(Guid.NewGuid(), name, birthDate, shortBio),
            autoSave: true
        );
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
