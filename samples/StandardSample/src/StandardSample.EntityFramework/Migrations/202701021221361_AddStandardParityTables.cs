namespace StandardSample.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddStandardParityTables : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AbpPermissions",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        GroupName = c.String(nullable: false, maxLength: 128),
                        Name = c.String(nullable: false, maxLength: 128),
                        ResourceName = c.String(maxLength: 256),
                        ManagementPermissionName = c.String(maxLength: 128),
                        ParentName = c.String(maxLength: 128),
                        DisplayName = c.String(maxLength: 256),
                        IsEnabled = c.Boolean(nullable: false),
                        MultiTenancySide = c.Byte(nullable: false),
                        Providers = c.String(maxLength: 1024),
                        StateCheckers = c.String(maxLength: 1024),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true);
            
            CreateTable(
                "dbo.AbpPermissionGroups",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 128),
                        DisplayName = c.String(maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true);
            
            CreateTable(
                "dbo.AbpSettingDefinitionRecords",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 256),
                        DisplayName = c.String(maxLength: 256),
                        Description = c.String(maxLength: 512),
                        DefaultValue = c.String(),
                        IsVisibleToClients = c.Boolean(nullable: false),
                        Providers = c.String(maxLength: 1024),
                        IsInherited = c.Boolean(nullable: false),
                        IsEncrypted = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true);
            
            CreateTable(
                "dbo.AbpFeatureGroups",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 128),
                        DisplayName = c.String(maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true);
            
            CreateTable(
                "dbo.AbpFeatures",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        GroupName = c.String(nullable: false, maxLength: 128),
                        Name = c.String(nullable: false, maxLength: 128),
                        ParentName = c.String(maxLength: 128),
                        DisplayName = c.String(maxLength: 256),
                        Description = c.String(maxLength: 512),
                        DefaultValue = c.String(),
                        IsVisibleToClients = c.Boolean(nullable: false),
                        IsAvailableToHost = c.Boolean(nullable: false),
                        AllowedProviders = c.String(maxLength: 1024),
                        ValueType = c.String(maxLength: 128),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.Name, unique: true);
            
            CreateTable(
                "dbo.AbpFeatureValues",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 128),
                        Value = c.String(nullable: false),
                        ProviderName = c.String(nullable: false, maxLength: 64),
                        ProviderKey = c.String(nullable: false, maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.Name, t.ProviderName, t.ProviderKey }, unique: true);
            
            CreateTable(
                "dbo.AbpBlobContainers",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        Name = c.String(nullable: false, maxLength: 128),
                        ConcurrencyStamp = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.TenantId, t.Name }, unique: true);
            
            CreateTable(
                "dbo.AbpBlobs",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ContainerId = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        Name = c.String(nullable: false, maxLength: 128),
                        Content = c.Binary(nullable: false),
                        ConcurrencyStamp = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.ContainerId, t.Name }, unique: true);
            
            CreateTable(
                "dbo.AbpBackgroundJobs",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ApplicationName = c.String(maxLength: 128),
                        JobName = c.String(nullable: false, maxLength: 128),
                        JobArgs = c.String(nullable: false),
                        TryCount = c.Short(nullable: false),
                        CreationTime = c.DateTime(nullable: false),
                        NextTryTime = c.DateTime(nullable: false),
                        LastTryTime = c.DateTime(),
                        IsAbandoned = c.Boolean(nullable: false),
                        CompletionTime = c.DateTime(),
                        Priority = c.Byte(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.ApplicationName, t.NextTryTime, t.IsAbandoned, t.CompletionTime });
            
        }
        
        public override void Down()
        {
            DropIndex("dbo.AbpBackgroundJobs", new[] { "ApplicationName", "NextTryTime", "IsAbandoned", "CompletionTime" });
            DropIndex("dbo.AbpBlobs", new[] { "ContainerId", "Name" });
            DropIndex("dbo.AbpBlobContainers", new[] { "TenantId", "Name" });
            DropIndex("dbo.AbpFeatureValues", new[] { "Name", "ProviderName", "ProviderKey" });
            DropIndex("dbo.AbpFeatures", new[] { "Name" });
            DropIndex("dbo.AbpFeatureGroups", new[] { "Name" });
            DropIndex("dbo.AbpSettingDefinitionRecords", new[] { "Name" });
            DropIndex("dbo.AbpPermissionGroups", new[] { "Name" });
            DropIndex("dbo.AbpPermissions", new[] { "Name" });
            DropTable("dbo.AbpBackgroundJobs");
            DropTable("dbo.AbpBlobs");
            DropTable("dbo.AbpBlobContainers");
            DropTable("dbo.AbpFeatureValues");
            DropTable("dbo.AbpFeatures");
            DropTable("dbo.AbpFeatureGroups");
            DropTable("dbo.AbpSettingDefinitionRecords");
            DropTable("dbo.AbpPermissionGroups");
            DropTable("dbo.AbpPermissions");
        }
    }
}
