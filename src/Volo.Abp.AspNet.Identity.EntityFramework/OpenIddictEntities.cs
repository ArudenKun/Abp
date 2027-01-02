using System;
using System.Data.Entity;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.OpenIddict;

public class OpenIddictApplication : Entity<Guid>, IHasConcurrencyStamp
{
    public virtual string? ApplicationType { get; set; }
    public virtual string? ClientId { get; set; }
    public virtual string? ClientSecret { get; set; }
    public virtual string? ClientType { get; set; }
    public virtual string? ConsentType { get; set; }
    public virtual string? DisplayName { get; set; }
    public virtual string? DisplayNames { get; set; }
    public virtual string? JsonWebKeySet { get; set; }
    public virtual string? Permissions { get; set; }
    public virtual string? PostLogoutRedirectUris { get; set; }
    public virtual string? Properties { get; set; }
    public virtual string? RedirectUris { get; set; }
    public virtual string? Requirements { get; set; }
    public virtual string? Settings { get; set; }
    public virtual string? FrontChannelLogoutUri { get; set; }
    public virtual string? ClientUri { get; set; }
    public virtual string? LogoUri { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
    public virtual DateTime? LastModificationTime { get; set; }
    public virtual Guid? LastModifierId { get; set; }
    public virtual bool IsDeleted { get; set; }
    public virtual Guid? DeleterId { get; set; }
    public virtual DateTime? DeletionTime { get; set; }
}

public class OpenIddictAuthorization : Entity<Guid>, IHasConcurrencyStamp
{
    public virtual Guid? ApplicationId { get; set; }
    public virtual DateTime? CreationDate { get; set; }
    public virtual string? Properties { get; set; }
    public virtual string? Scopes { get; set; }
    public virtual string? Status { get; set; }
    public virtual string? Subject { get; set; }
    public virtual string? Type { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;
}

public class OpenIddictScope : Entity<Guid>, IHasConcurrencyStamp
{
    public virtual string? Description { get; set; }
    public virtual string? Descriptions { get; set; }
    public virtual string? DisplayName { get; set; }
    public virtual string? DisplayNames { get; set; }
    public virtual string? Name { get; set; }
    public virtual string? Properties { get; set; }
    public virtual string? Resources { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;
    public virtual DateTime CreationTime { get; set; }
    public virtual Guid? CreatorId { get; set; }
    public virtual DateTime? LastModificationTime { get; set; }
    public virtual Guid? LastModifierId { get; set; }
    public virtual bool IsDeleted { get; set; }
    public virtual Guid? DeleterId { get; set; }
    public virtual DateTime? DeletionTime { get; set; }
}

public class OpenIddictToken : Entity<Guid>, IHasConcurrencyStamp
{
    public virtual Guid? ApplicationId { get; set; }
    public virtual Guid? AuthorizationId { get; set; }
    public virtual DateTime? CreationDate { get; set; }
    public virtual DateTime? ExpirationDate { get; set; }
    public virtual string? Payload { get; set; }
    public virtual string? Properties { get; set; }
    public virtual DateTime? RedemptionDate { get; set; }
    public virtual string? ReferenceId { get; set; }
    public virtual string? Status { get; set; }
    public virtual string? Subject { get; set; }
    public virtual string? Type { get; set; }
    public virtual string? ExtraPropertiesJson { get; set; } = "{}";
    public virtual string ConcurrencyStamp { get; set; } = string.Empty;
}

public static class AbpOpenIddictModelBuilderExtensions
{
    public static void ConfigureOpenIddict(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var application = modelBuilder.Entity<OpenIddictApplication>();
        application.ToTable("OpenIddictApplications");
        application.HasKey(x => x.Id);
        application.Property(x => x.ApplicationType).HasMaxLength(50);
        application.Property(x => x.ClientId).HasMaxLength(100);
        application.Property(x => x.ClientType).HasMaxLength(50);
        application.Property(x => x.ConsentType).HasMaxLength(50);
        application.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        application.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        application.HasIndex(x => x.ClientId).HasName("IX_OpenIddictApplications_ClientId");

        var authorization = modelBuilder.Entity<OpenIddictAuthorization>();
        authorization.ToTable("OpenIddictAuthorizations");
        authorization.HasKey(x => x.Id);
        authorization.Property(x => x.Status).HasMaxLength(50);
        authorization.Property(x => x.Subject).HasMaxLength(400);
        authorization.Property(x => x.Type).HasMaxLength(50);
        authorization.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        authorization.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        authorization.HasIndex(x => new { x.ApplicationId, x.Status, x.Subject, x.Type }).HasName("IX_OpenIddictAuthorizations_ApplicationId_Status_Subject_Type");

        var scope = modelBuilder.Entity<OpenIddictScope>();
        scope.ToTable("OpenIddictScopes");
        scope.HasKey(x => x.Id);
        scope.Property(x => x.Name).HasMaxLength(200);
        scope.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        scope.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        scope.HasIndex(x => x.Name).HasName("IX_OpenIddictScopes_Name");

        var token = modelBuilder.Entity<OpenIddictToken>();
        token.ToTable("OpenIddictTokens");
        token.HasKey(x => x.Id);
        token.Property(x => x.ReferenceId).HasMaxLength(100);
        token.Property(x => x.Status).HasMaxLength(50);
        token.Property(x => x.Subject).HasMaxLength(400);
        token.Property(x => x.Type).HasMaxLength(150);
        token.Property(x => x.ExtraPropertiesJson).IsRequired().HasColumnName("ExtraProperties");
        token.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        token.HasIndex(x => new { x.ApplicationId, x.Status, x.Subject, x.Type }).HasName("IX_OpenIddictTokens_ApplicationId_Status_Subject_Type");
        token.HasIndex(x => x.AuthorizationId).HasName("IX_OpenIddictTokens_AuthorizationId");
        token.HasIndex(x => x.ReferenceId).HasName("IX_OpenIddictTokens_ReferenceId");
    }
}
