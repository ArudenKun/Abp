namespace Abp.AspNet.SampleApp.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAuthors : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Authors",
                c => new
                    {
                        Id = c.Guid(nullable: false),
                        ExtraPropertiesJson = c.String(),
                        TenantId = c.Guid(),
                        Name = c.String(nullable: false, maxLength: 64),
                        BirthDate = c.DateTime(nullable: false),
                        ShortBio = c.String(maxLength: 256),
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
            
            AddColumn("dbo.Books", "AuthorId", c => c.Guid(nullable: true));

            Sql(@"
INSERT INTO dbo.Authors
    (Id, TenantId, Name, BirthDate, ShortBio, IsDeleted, CreationTime, ConcurrencyStamp)
SELECT
    NEWID(),
    b.TenantId,
    b.AuthorName,
    CONVERT(datetime, '1900-01-01T00:00:00', 126),
    '',
    0,
    GETUTCDATE(),
    CONVERT(nvarchar(36), NEWID())
FROM (
    SELECT DISTINCT
        TenantId,
        ISNULL(NULLIF(LTRIM(RTRIM(AuthorName)), ''), 'Unknown Author') AS AuthorName
    FROM dbo.Books
) b;");

            Sql(@"
UPDATE b
SET b.AuthorId = a.Id
FROM dbo.Books b
INNER JOIN dbo.Authors a
    ON ISNULL(b.TenantId, '00000000-0000-0000-0000-000000000000') = ISNULL(a.TenantId, '00000000-0000-0000-0000-000000000000')
    AND a.Name = ISNULL(NULLIF(LTRIM(RTRIM(b.AuthorName)), ''), 'Unknown Author');");

            AlterColumn("dbo.Books", "AuthorId", c => c.Guid(nullable: false));
            AlterColumn("dbo.Books", "Name", c => c.String(nullable: false, maxLength: 128));
            CreateIndex("dbo.Books", "AuthorId");
            DropColumn("dbo.Books", "AuthorName");
        }
        
        public override void Down()
        {
            AddColumn("dbo.Books", "AuthorName", c => c.String());

            Sql(@"
UPDATE b
SET b.AuthorName = a.Name
FROM dbo.Books b
INNER JOIN dbo.Authors a ON b.AuthorId = a.Id;");

            DropIndex("dbo.Books", new[] { "AuthorId" });
            AlterColumn("dbo.Books", "Name", c => c.String());
            DropColumn("dbo.Books", "AuthorId");
            DropTable("dbo.Authors");
        }
    }
}
