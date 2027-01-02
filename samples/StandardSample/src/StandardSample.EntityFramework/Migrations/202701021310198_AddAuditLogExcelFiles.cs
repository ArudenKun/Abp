namespace StandardSample.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAuditLogExcelFiles : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AbpAuditLogExcelFiles",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        TenantId = c.Guid(),
                        FileName = c.String(nullable: false, maxLength: 256),
                        CreationTime = c.DateTime(nullable: false),
                        CreatorId = c.Guid(),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropTable("dbo.AbpAuditLogExcelFiles");
        }
    }
}
