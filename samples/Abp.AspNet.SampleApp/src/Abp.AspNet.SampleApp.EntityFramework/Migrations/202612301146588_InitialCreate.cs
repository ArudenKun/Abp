namespace Abp.AspNet.SampleApp.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InitialCreate : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Books",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ExtraPropertiesJson = c.String(),
                        TenantId = c.Guid(),
                        Name = c.String(),
                        Type = c.Int(nullable: false),
                        PublishDate = c.DateTime(nullable: false),
                        Price = c.Single(nullable: false),
                        AuthorName = c.String(),
                        IsDeleted = c.Boolean(nullable: false),
                        DeleterId = c.Guid(),
                        DeletionTime = c.DateTime(),
                        LastModificationTime = c.DateTime(),
                        LastModifierId = c.Guid(),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        ConcurrencyStamp = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpPermissionGrants",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        Name = c.String(nullable: false, maxLength: 128),
                        ProviderName = c.String(nullable: false, maxLength: 64),
                        ProviderKey = c.String(nullable: false, maxLength: 256),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        ConcurrencyStamp = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.Name, t.ProviderName, t.ProviderKey }, unique: true);
            
            CreateTable(
                "dbo.AbpRoleClaims",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        RoleId = c.Guid(nullable: false),
                        ClaimType = c.String(nullable: false, maxLength: 256),
                        ClaimValue = c.String(maxLength: 1024),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpRoles",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ExtraPropertiesJson = c.String(),
                        TenantId = c.Guid(),
                        Name = c.String(nullable: false, maxLength: 256),
                        NormalizedName = c.String(nullable: false, maxLength: 256),
                        IsDefault = c.Boolean(nullable: false),
                        IsStatic = c.Boolean(nullable: false),
                        IsPublic = c.Boolean(nullable: false),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        ConcurrencyStamp = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.NormalizedName, unique: true);
            
            CreateTable(
                "dbo.AbpUserClaims",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        UserId = c.Guid(nullable: false),
                        ClaimType = c.String(nullable: false, maxLength: 256),
                        ClaimValue = c.String(maxLength: 1024),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpUserRoles",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        UserId = c.Guid(nullable: false),
                        RoleId = c.Guid(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.UserId, t.RoleId }, unique: true);
            
            CreateTable(
                "dbo.AbpUsers",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ExtraPropertiesJson = c.String(),
                        TenantId = c.Guid(),
                        UserName = c.String(nullable: false, maxLength: 256),
                        NormalizedUserName = c.String(nullable: false, maxLength: 256),
                        Name = c.String(maxLength: 64),
                        Surname = c.String(maxLength: 64),
                        Email = c.String(nullable: false, maxLength: 256),
                        NormalizedEmail = c.String(nullable: false, maxLength: 256),
                        EmailConfirmed = c.Boolean(nullable: false),
                        PasswordHash = c.String(maxLength: 256),
                        SecurityStamp = c.String(maxLength: 128),
                        IsExternal = c.Boolean(nullable: false),
                        PhoneNumber = c.String(maxLength: 32),
                        PhoneNumberConfirmed = c.Boolean(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                        TwoFactorEnabled = c.Boolean(nullable: false),
                        LockoutEnd = c.DateTimeOffset(precision: 7),
                        LockoutEnabled = c.Boolean(nullable: false),
                        AccessFailedCount = c.Int(nullable: false),
                        ShouldChangePasswordOnNextLogin = c.Boolean(nullable: false),
                        LastPasswordChangeTime = c.DateTimeOffset(precision: 7),
                        LastSignInTime = c.DateTimeOffset(precision: 7),
                        IsDeleted = c.Boolean(nullable: false),
                        DeleterId = c.Guid(),
                        DeletionTime = c.DateTime(),
                        LastModificationTime = c.DateTime(),
                        LastModifierId = c.Guid(),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        ConcurrencyStamp = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.NormalizedUserName, unique: true)
                .Index(t => t.NormalizedEmail, unique: true);
            
        }
        
        public override void Down()
        {
            DropIndex("dbo.AbpUsers", new[] { "NormalizedEmail" });
            DropIndex("dbo.AbpUsers", new[] { "NormalizedUserName" });
            DropIndex("dbo.AbpUserRoles", new[] { "UserId", "RoleId" });
            DropIndex("dbo.AbpRoles", new[] { "NormalizedName" });
            DropIndex("dbo.AbpPermissionGrants", new[] { "Name", "ProviderName", "ProviderKey" });
            DropTable("dbo.AbpUsers");
            DropTable("dbo.AbpUserRoles");
            DropTable("dbo.AbpUserClaims");
            DropTable("dbo.AbpRoles");
            DropTable("dbo.AbpRoleClaims");
            DropTable("dbo.AbpPermissionGrants");
            DropTable("dbo.Books");
        }
    }
}
