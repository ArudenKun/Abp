namespace Abp.AspNet.SampleApp.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddResourcePermissionGrants : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AbpResourcePermissionGrants",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        Name = c.String(nullable: false, maxLength: 128),
                        ProviderName = c.String(nullable: false, maxLength: 64),
                        ProviderKey = c.String(nullable: false, maxLength: 64),
                        ResourceName = c.String(nullable: false, maxLength: 256),
                        ResourceKey = c.String(nullable: false, maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.TenantId, t.Name, t.ResourceName, t.ResourceKey, t.ProviderName, t.ProviderKey }, unique: true);
            
        }
        
        public override void Down()
        {
            DropIndex("dbo.AbpResourcePermissionGrants", new[] { "TenantId", "Name", "ResourceName", "ResourceKey", "ProviderName", "ProviderKey" });
            DropTable("dbo.AbpResourcePermissionGrants");
        }
    }
}
