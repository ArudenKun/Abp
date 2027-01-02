using System.Data.Common;
using System.Data.Entity;
using Volo.Abp.EntityFramework;
using Volo.Abp.PermissionManagement;

namespace Volo.Abp.Identity.EntityFramework;

public abstract class AbpIdentityDbContext<TDbContext> : AbpDbContext<TDbContext>
    where TDbContext : DbContext
{
    public DbSet<IdentityUser> Users { get; set; } = null!;

    public DbSet<IdentityRole> Roles { get; set; } = null!;

    public DbSet<IdentityUserRole> UserRoles { get; set; } = null!;

    public DbSet<IdentityUserClaim> UserClaims { get; set; } = null!;

    public DbSet<IdentityUserLogin> UserLogins { get; set; } = null!;

    public DbSet<IdentityRoleClaim> RoleClaims { get; set; } = null!;

    public DbSet<PermissionGrant> PermissionGrants { get; set; } = null!;

    public DbSet<ResourcePermissionGrant> ResourcePermissionGrants { get; set; } = null!;

    public DbSet<PermissionDefinitionRecord> PermissionDefinitions { get; set; } = null!;

    public DbSet<PermissionGroupDefinitionRecord> PermissionGroups { get; set; } = null!;

    protected AbpIdentityDbContext()
    {
    }

    protected AbpIdentityDbContext(string nameOrConnectionString)
        : base(nameOrConnectionString)
    {
    }

    protected AbpIdentityDbContext(DbConnection existingConnection, bool contextOwnsConnection)
        : base(existingConnection, contextOwnsConnection)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureIdentity(modelBuilder);
        ConfigurePermissionManagement(modelBuilder);
    }

    protected virtual void ConfigureIdentity(DbModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<IdentityUser>();
        user.ToTable("AbpUsers");
        user.HasKey(x => x.Id);
        user.Ignore(x => x.Roles);
        user.Ignore(x => x.Claims);
        user.Ignore(x => x.Logins);
        user.Property(x => x.ExtraPropertiesJson).HasColumnName("ExtraProperties");
        user.Property(x => x.UserName).IsRequired().HasMaxLength(256);
        user.Property(x => x.NormalizedUserName).IsRequired().HasMaxLength(256);
        user.Property(x => x.Email).IsRequired().HasMaxLength(256);
        user.Property(x => x.NormalizedEmail).IsRequired().HasMaxLength(256);
        user.Property(x => x.Name).HasMaxLength(64);
        user.Property(x => x.Surname).HasMaxLength(64);
        user.Property(x => x.PasswordHash).HasMaxLength(256);
        user.Property(x => x.SecurityStamp).HasMaxLength(128);
        user.Property(x => x.PhoneNumber).HasMaxLength(32);
        user.HasIndex(x => x.NormalizedUserName).IsUnique();
        user.HasIndex(x => x.NormalizedEmail).IsUnique();

        var role = modelBuilder.Entity<IdentityRole>();
        role.ToTable("AbpRoles");
        role.HasKey(x => x.Id);
        role.Ignore(x => x.Claims);
        role.Property(x => x.ExtraPropertiesJson).HasColumnName("ExtraProperties");
        role.Property(x => x.Name).IsRequired().HasMaxLength(256);
        role.Property(x => x.NormalizedName).IsRequired().HasMaxLength(256);
        role.HasIndex(x => x.NormalizedName).IsUnique();

        var userRole = modelBuilder.Entity<IdentityUserRole>();
        userRole.ToTable("AbpUserRoles");
        userRole.HasKey(x => x.Id);
        userRole.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();

        var userClaim = modelBuilder.Entity<IdentityUserClaim>();
        userClaim.ToTable("AbpUserClaims");
        userClaim.HasKey(x => x.Id);
        userClaim.Property(x => x.ClaimType).IsRequired().HasMaxLength(256);
        userClaim.Property(x => x.ClaimValue).HasMaxLength(1024);

        var roleClaim = modelBuilder.Entity<IdentityRoleClaim>();
        roleClaim.ToTable("AbpRoleClaims");
        roleClaim.HasKey(x => x.Id);
        roleClaim.Property(x => x.ClaimType).IsRequired().HasMaxLength(256);
        roleClaim.Property(x => x.ClaimValue).HasMaxLength(1024);

        var userLogin = modelBuilder.Entity<IdentityUserLogin>();
        userLogin.ToTable("AbpUserLogins");
        userLogin.HasKey(x => new { x.UserId, x.LoginProvider, x.ProviderKey });
        userLogin.Property(x => x.LoginProvider).IsRequired().HasMaxLength(96);
        userLogin.Property(x => x.ProviderKey).IsRequired().HasMaxLength(196);
        userLogin.Property(x => x.ProviderDisplayName).HasMaxLength(128);
        userLogin.HasIndex(x => new { x.LoginProvider, x.ProviderKey });

        ConfigureExtendedIdentity(modelBuilder);
    }

    protected virtual void ConfigureExtendedIdentity(DbModelBuilder modelBuilder)
    {
        var claimType = modelBuilder.Entity<IdentityClaimType>();
        claimType.ToTable("AbpClaimTypes");
        claimType.HasKey(x => x.Id);
        claimType.Property(x => x.Name).IsRequired().HasMaxLength(256);
        claimType.Property(x => x.Regex).HasMaxLength(512);
        claimType.Property(x => x.RegexDescription).HasMaxLength(128);
        claimType.Property(x => x.Description).HasMaxLength(256);
        claimType.Property(x => x.ExtraPropertiesJson).HasColumnName("ExtraProperties");
        claimType.Property(x => x.ConcurrencyStamp).HasMaxLength(40);

        var organizationUnit = modelBuilder.Entity<OrganizationUnit>();
        organizationUnit.ToTable("AbpOrganizationUnits");
        organizationUnit.HasKey(x => x.Id);
        organizationUnit.Property(x => x.Code).IsRequired().HasMaxLength(95);
        organizationUnit.Property(x => x.DisplayName).IsRequired().HasMaxLength(128);
        organizationUnit.Property(x => x.ExtraPropertiesJson).HasColumnName("ExtraProperties");
        organizationUnit.Property(x => x.ConcurrencyStamp).HasMaxLength(40);

        var organizationUnitRole = modelBuilder.Entity<OrganizationUnitRole>();
        organizationUnitRole.ToTable("AbpOrganizationUnitRoles");
        organizationUnitRole.HasKey(x => x.Id);

        var userOrganizationUnit = modelBuilder.Entity<IdentityUserOrganizationUnit>();
        userOrganizationUnit.ToTable("AbpUserOrganizationUnits");
        userOrganizationUnit.HasKey(x => x.Id);

        var securityLog = modelBuilder.Entity<IdentitySecurityLog>();
        securityLog.ToTable("AbpSecurityLogs");
        securityLog.HasKey(x => x.Id);
        securityLog.Property(x => x.ApplicationName).HasMaxLength(96);
        securityLog.Property(x => x.Identity).HasMaxLength(96);
        securityLog.Property(x => x.Action).HasMaxLength(96);
        securityLog.Property(x => x.UserName).HasMaxLength(256);
        securityLog.Property(x => x.TenantName).HasMaxLength(64);
        securityLog.Property(x => x.ClientId).HasMaxLength(64);
        securityLog.Property(x => x.CorrelationId).HasMaxLength(64);
        securityLog.Property(x => x.ClientIpAddress).HasMaxLength(64);
        securityLog.Property(x => x.BrowserInfo).HasMaxLength(512);
        securityLog.Property(x => x.ExtraPropertiesJson).HasColumnName("ExtraProperties");
        securityLog.Property(x => x.ConcurrencyStamp).HasMaxLength(40);

        var linkUser = modelBuilder.Entity<IdentityLinkUser>();
        linkUser.ToTable("AbpLinkUsers");
        linkUser.HasKey(x => x.Id);

        var delegation = modelBuilder.Entity<IdentityUserDelegation>();
        delegation.ToTable("AbpUserDelegations");
        delegation.HasKey(x => x.Id);

        var session = modelBuilder.Entity<IdentitySession>();
        session.ToTable("AbpSessions");
        session.HasKey(x => x.Id);
        session.Property(x => x.SessionId).IsRequired().HasMaxLength(128);
        session.Property(x => x.Device).IsRequired().HasMaxLength(64);
        session.Property(x => x.DeviceInfo).HasMaxLength(256);
        session.Property(x => x.ClientId).HasMaxLength(64);
        session.Property(x => x.IpAddresses).HasMaxLength(2048);
        session.Property(x => x.ExtraPropertiesJson).HasColumnName("ExtraProperties");

        var passkey = modelBuilder.Entity<IdentityUserPasskey>();
        passkey.ToTable("AbpUserPasskeys");
        passkey.HasKey(x => x.Id);
        passkey.Property(x => x.CredentialId).IsRequired().HasMaxLength(1024);

        var passwordHistory = modelBuilder.Entity<IdentityUserPasswordHistory>();
        passwordHistory.ToTable("AbpUserPasswordHistories");
        passwordHistory.HasKey(x => x.Id);
        passwordHistory.Property(x => x.Password).IsRequired().HasMaxLength(256);

        var token = modelBuilder.Entity<IdentityUserToken>();
        token.ToTable("AbpUserTokens");
        token.HasKey(x => x.Id);
        token.Property(x => x.LoginProvider).IsRequired().HasMaxLength(64);
        token.Property(x => x.Name).IsRequired().HasMaxLength(128);
    }

    protected virtual void ConfigurePermissionManagement(DbModelBuilder modelBuilder)
    {
        var grant = modelBuilder.Entity<PermissionGrant>();
        grant.ToTable("AbpPermissionGrants");
        grant.HasKey(x => x.Id);
        grant.Property(x => x.Name).IsRequired().HasMaxLength(128);
        grant.Property(x => x.ProviderName).IsRequired().HasMaxLength(64);
        grant.Property(x => x.ProviderKey).IsRequired().HasMaxLength(256);
        grant.HasIndex(x => new { x.Name, x.ProviderName, x.ProviderKey }).IsUnique();

        var resourceGrant = modelBuilder.Entity<ResourcePermissionGrant>();
        resourceGrant.ToTable("AbpResourcePermissionGrants");
        resourceGrant.HasKey(x => x.Id);
        resourceGrant.Property(x => x.Name).IsRequired().HasMaxLength(128);
        resourceGrant
            .Property(x => x.ResourceName)
            .IsRequired()
            .HasMaxLength(PermissionGrantConsts.MaxResourceNameLength);
        resourceGrant
            .Property(x => x.ResourceKey)
            .IsRequired()
            .HasMaxLength(PermissionGrantConsts.MaxResourceKeyLength);
        resourceGrant
            .Property(x => x.ProviderName)
            .IsRequired()
            .HasMaxLength(PermissionGrantConsts.MaxProviderNameLength);
        resourceGrant
            .Property(x => x.ProviderKey)
            .IsRequired()
            .HasMaxLength(PermissionGrantConsts.MaxProviderKeyLength);
        resourceGrant
            .HasIndex(x => new
            {
                x.TenantId,
                x.Name,
                x.ResourceName,
                x.ResourceKey,
                x.ProviderName,
                x.ProviderKey
            })
            .IsUnique();

        var definition = modelBuilder.Entity<PermissionDefinitionRecord>();
        definition.ToTable("AbpPermissions");
        definition.HasKey(x => x.Id);
        definition.Ignore(x => x.ExtraProperties);
        definition.Property(x => x.GroupName).IsRequired().HasMaxLength(128);
        definition.Property(x => x.Name).IsRequired().HasMaxLength(128);
        definition.Property(x => x.ResourceName).HasMaxLength(256);
        definition.Property(x => x.ManagementPermissionName).HasMaxLength(128);
        definition.Property(x => x.ParentName).HasMaxLength(128);
        definition.Property(x => x.DisplayName).HasMaxLength(256);
        definition.Property(x => x.Providers).HasMaxLength(1024);
        definition.Property(x => x.StateCheckers).HasMaxLength(1024);
        definition.HasIndex(x => x.Name).IsUnique();

        var group = modelBuilder.Entity<PermissionGroupDefinitionRecord>();
        group.ToTable("AbpPermissionGroups");
        group.HasKey(x => x.Id);
        group.Ignore(x => x.ExtraProperties);
        group.Property(x => x.Name).IsRequired().HasMaxLength(128);
        group.Property(x => x.DisplayName).HasMaxLength(256);
        group.HasIndex(x => x.Name).IsUnique();
    }
}
