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
