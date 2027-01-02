namespace StandardSample.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddUserLogins : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AbpUserLogins",
                c => new
                    {
                        UserId = c.Guid(nullable: false),
                        LoginProvider = c.String(nullable: false, maxLength: 96),
                        ProviderKey = c.String(nullable: false, maxLength: 196),
                        TenantId = c.Guid(),
                        ProviderDisplayName = c.String(maxLength: 128),
                    })
                .PrimaryKey(t => new { t.UserId, t.LoginProvider, t.ProviderKey })
                .Index(t => new { t.LoginProvider, t.ProviderKey });
            
        }
        
        public override void Down()
        {
            DropIndex("dbo.AbpUserLogins", new[] { "LoginProvider", "ProviderKey" });
            DropTable("dbo.AbpUserLogins");
        }
    }
}
