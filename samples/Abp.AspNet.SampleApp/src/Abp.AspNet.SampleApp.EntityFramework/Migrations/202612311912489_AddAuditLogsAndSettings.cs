namespace Abp.AspNet.SampleApp.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAuditLogsAndSettings : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AbpAuditLogActions",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        AuditLogId = c.Guid(nullable: false),
                        ServiceName = c.String(maxLength: 256),
                        MethodName = c.String(maxLength: 256),
                        Parameters = c.String(),
                        ExecutionTime = c.DateTime(nullable: false),
                        ExecutionDuration = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AbpAuditLogs", t => t.AuditLogId, cascadeDelete: true)
                .Index(t => t.AuditLogId);
            
            CreateTable(
                "dbo.AbpAuditLogs",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ApplicationName = c.String(maxLength: 128),
                        UserId = c.Guid(),
                        UserName = c.String(maxLength: 256),
                        TenantId = c.Guid(),
                        TenantName = c.String(maxLength: 128),
                        ImpersonatorUserId = c.Guid(),
                        ImpersonatorUserName = c.String(maxLength: 256),
                        ImpersonatorTenantId = c.Guid(),
                        ImpersonatorTenantName = c.String(maxLength: 128),
                        ExecutionTime = c.DateTime(nullable: false),
                        ExecutionDuration = c.Int(nullable: false),
                        ClientIpAddress = c.String(maxLength: 64),
                        ClientName = c.String(maxLength: 128),
                        ClientId = c.String(maxLength: 128),
                        CorrelationId = c.String(maxLength: 128),
                        BrowserInfo = c.String(maxLength: 1024),
                        HttpMethod = c.String(maxLength: 16),
                        Url = c.String(maxLength: 2048),
                        Exceptions = c.String(),
                        Comments = c.String(maxLength: 2048),
                        HttpStatusCode = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.UserId)
                .Index(t => t.ExecutionTime)
                .Index(t => t.HttpMethod)
                .Index(t => t.HttpStatusCode);
            
            CreateTable(
                "dbo.AbpEntityChanges",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        AuditLogId = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        ChangeTime = c.DateTime(nullable: false),
                        ChangeType = c.Byte(nullable: false),
                        EntityTenantId = c.Guid(),
                        EntityId = c.String(maxLength: 256),
                        EntityTypeFullName = c.String(maxLength: 512),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AbpAuditLogs", t => t.AuditLogId, cascadeDelete: true)
                .Index(t => t.AuditLogId)
                .Index(t => t.ChangeTime);
            
            CreateTable(
                "dbo.AbpEntityPropertyChanges",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        EntityChangeId = c.Guid(nullable: false),
                        NewValue = c.String(),
                        OriginalValue = c.String(),
                        PropertyName = c.String(maxLength: 256),
                        PropertyTypeFullName = c.String(maxLength: 512),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AbpEntityChanges", t => t.EntityChangeId, cascadeDelete: true)
                .Index(t => t.EntityChangeId);
            
            CreateTable(
                "dbo.AbpSettings",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        Name = c.String(nullable: false, maxLength: 256),
                        Value = c.String(nullable: false),
                        ProviderName = c.String(maxLength: 64),
                        ProviderKey = c.String(maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.Name, t.ProviderName, t.ProviderKey }, unique: true);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.AbpEntityChanges", "AuditLogId", "dbo.AbpAuditLogs");
            DropForeignKey("dbo.AbpEntityPropertyChanges", "EntityChangeId", "dbo.AbpEntityChanges");
            DropForeignKey("dbo.AbpAuditLogActions", "AuditLogId", "dbo.AbpAuditLogs");
            DropIndex("dbo.AbpSettings", new[] { "Name", "ProviderName", "ProviderKey" });
            DropIndex("dbo.AbpEntityPropertyChanges", new[] { "EntityChangeId" });
            DropIndex("dbo.AbpEntityChanges", new[] { "ChangeTime" });
            DropIndex("dbo.AbpEntityChanges", new[] { "AuditLogId" });
            DropIndex("dbo.AbpAuditLogs", new[] { "HttpStatusCode" });
            DropIndex("dbo.AbpAuditLogs", new[] { "HttpMethod" });
            DropIndex("dbo.AbpAuditLogs", new[] { "ExecutionTime" });
            DropIndex("dbo.AbpAuditLogs", new[] { "UserId" });
            DropIndex("dbo.AbpAuditLogActions", new[] { "AuditLogId" });
            DropTable("dbo.AbpSettings");
            DropTable("dbo.AbpEntityPropertyChanges");
            DropTable("dbo.AbpEntityChanges");
            DropTable("dbo.AbpAuditLogs");
            DropTable("dbo.AbpAuditLogActions");
        }
    }
}
