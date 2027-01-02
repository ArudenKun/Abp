namespace Abp.AspNet.SampleApp.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class DropPermissionGrantAuditColumns : DbMigration
    {
        public override void Up()
        {
            DropColumn("dbo.AbpPermissionGrants", "CreationTime");
            DropColumn("dbo.AbpPermissionGrants", "CreatorId");
            DropColumn("dbo.AbpPermissionGrants", "ConcurrencyStamp");
        }
        
        public override void Down()
        {
            AddColumn("dbo.AbpPermissionGrants", "ConcurrencyStamp", c => c.String());
            AddColumn("dbo.AbpPermissionGrants", "CreatorId", c => c.Guid());
            AddColumn("dbo.AbpPermissionGrants", "CreationTime", c => c.DateTime(nullable: false));
        }
    }
}
