namespace StandardSample.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddRemainingStandardTables : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AbpClaimTypes",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 256),
                        Required = c.Boolean(nullable: false),
                        IsStatic = c.Boolean(nullable: false),
                        Regex = c.String(maxLength: 512),
                        RegexDescription = c.String(maxLength: 128),
                        Description = c.String(maxLength: 256),
                        ValueType = c.Int(nullable: false),
                        CreationTime = c.DateTime(nullable: false),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpOrganizationUnits",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        ParentId = c.Guid(),
                        Code = c.String(nullable: false, maxLength: 95),
                        DisplayName = c.String(nullable: false, maxLength: 128),
                        EntityVersion = c.Int(nullable: false),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        LastModificationTime = c.DateTime(),
                        LastModifierId = c.Guid(),
                        IsDeleted = c.Boolean(nullable: false),
                        DeleterId = c.Guid(),
                        DeletionTime = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpOrganizationUnitRoles",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        RoleId = c.Guid(nullable: false),
                        OrganizationUnitId = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpUserOrganizationUnits",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        UserId = c.Guid(nullable: false),
                        OrganizationUnitId = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpSecurityLogs",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        ApplicationName = c.String(maxLength: 96),
                        Identity = c.String(maxLength: 96),
                        Action = c.String(maxLength: 96),
                        UserId = c.Guid(),
                        UserName = c.String(maxLength: 256),
                        TenantName = c.String(maxLength: 64),
                        ClientId = c.String(maxLength: 64),
                        CorrelationId = c.String(maxLength: 64),
                        ClientIpAddress = c.String(maxLength: 64),
                        BrowserInfo = c.String(maxLength: 512),
                        CreationTime = c.DateTime(nullable: false),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpLinkUsers",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        SourceUserId = c.Guid(nullable: false),
                        SourceTenantId = c.Guid(),
                        TargetUserId = c.Guid(nullable: false),
                        TargetTenantId = c.Guid(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpUserDelegations",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        SourceUserId = c.Guid(nullable: false),
                        TargetUserId = c.Guid(nullable: false),
                        StartTime = c.DateTime(nullable: false),
                        EndTime = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpSessions",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        SessionId = c.String(nullable: false, maxLength: 128),
                        Device = c.String(nullable: false, maxLength: 64),
                        DeviceInfo = c.String(maxLength: 256),
                        TenantId = c.Guid(),
                        UserId = c.Guid(nullable: false),
                        ClientId = c.String(maxLength: 64),
                        IpAddresses = c.String(maxLength: 2048),
                        SignedIn = c.DateTime(nullable: false),
                        LastAccessed = c.DateTime(),
                        ExtraProperties = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpUserPasskeys",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        CredentialId = c.Binary(nullable: false, maxLength: 1024),
                        TenantId = c.Guid(),
                        UserId = c.Guid(nullable: false),
                        Data = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpUserPasswordHistories",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        UserId = c.Guid(nullable: false),
                        Password = c.String(nullable: false, maxLength: 256),
                        TenantId = c.Guid(),
                        CreatedAt = c.DateTimeOffset(nullable: false, precision: 7),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpUserTokens",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        UserId = c.Guid(nullable: false),
                        LoginProvider = c.String(nullable: false, maxLength: 64),
                        Name = c.String(nullable: false, maxLength: 128),
                        TenantId = c.Guid(),
                        Value = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpTenants",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 64),
                        NormalizedName = c.String(nullable: false, maxLength: 64),
                        EntityVersion = c.Int(nullable: false),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        LastModificationTime = c.DateTime(),
                        LastModifierId = c.Guid(),
                        IsDeleted = c.Boolean(nullable: false),
                        DeleterId = c.Guid(),
                        DeletionTime = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AbpTenantConnectionStrings",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 64),
                        Value = c.String(nullable: false, maxLength: 1024),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.OpenIddictApplications",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ApplicationType = c.String(maxLength: 50),
                        ClientId = c.String(maxLength: 100),
                        ClientSecret = c.String(),
                        ClientType = c.String(maxLength: 50),
                        ConsentType = c.String(maxLength: 50),
                        DisplayName = c.String(),
                        DisplayNames = c.String(),
                        JsonWebKeySet = c.String(),
                        Permissions = c.String(),
                        PostLogoutRedirectUris = c.String(),
                        Properties = c.String(),
                        RedirectUris = c.String(),
                        Requirements = c.String(),
                        Settings = c.String(),
                        FrontChannelLogoutUri = c.String(),
                        ClientUri = c.String(),
                        LogoUri = c.String(),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        LastModificationTime = c.DateTime(),
                        LastModifierId = c.Guid(),
                        IsDeleted = c.Boolean(nullable: false),
                        DeleterId = c.Guid(),
                        DeletionTime = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.OpenIddictAuthorizations",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ApplicationId = c.Guid(),
                        CreationDate = c.DateTime(),
                        Properties = c.String(),
                        Scopes = c.String(),
                        Status = c.String(maxLength: 50),
                        Subject = c.String(maxLength: 400),
                        Type = c.String(maxLength: 50),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.OpenIddictScopes",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Description = c.String(),
                        Descriptions = c.String(),
                        DisplayName = c.String(),
                        DisplayNames = c.String(),
                        Name = c.String(maxLength: 200),
                        Properties = c.String(),
                        Resources = c.String(),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                        LastModificationTime = c.DateTime(),
                        LastModifierId = c.Guid(),
                        IsDeleted = c.Boolean(nullable: false),
                        DeleterId = c.Guid(),
                        DeletionTime = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.OpenIddictTokens",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ApplicationId = c.Guid(),
                        AuthorizationId = c.Guid(),
                        CreationDate = c.DateTime(),
                        ExpirationDate = c.DateTime(),
                        Payload = c.String(),
                        Properties = c.String(),
                        RedemptionDate = c.DateTime(),
                        ReferenceId = c.String(maxLength: 100),
                        Status = c.String(maxLength: 50),
                        Subject = c.String(maxLength: 400),
                        Type = c.String(maxLength: 150),
                        ExtraProperties = c.String(),
                        ConcurrencyStamp = c.String(maxLength: 40),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropTable("dbo.OpenIddictTokens");
            DropTable("dbo.OpenIddictScopes");
            DropTable("dbo.OpenIddictAuthorizations");
            DropTable("dbo.OpenIddictApplications");
            DropTable("dbo.AbpTenantConnectionStrings");
            DropTable("dbo.AbpTenants");
            DropTable("dbo.AbpUserTokens");
            DropTable("dbo.AbpUserPasswordHistories");
            DropTable("dbo.AbpUserPasskeys");
            DropTable("dbo.AbpSessions");
            DropTable("dbo.AbpUserDelegations");
            DropTable("dbo.AbpLinkUsers");
            DropTable("dbo.AbpSecurityLogs");
            DropTable("dbo.AbpUserOrganizationUnits");
            DropTable("dbo.AbpOrganizationUnitRoles");
            DropTable("dbo.AbpOrganizationUnits");
            DropTable("dbo.AbpClaimTypes");
        }
    }
}
