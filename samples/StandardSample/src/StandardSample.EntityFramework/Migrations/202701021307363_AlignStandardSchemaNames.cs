namespace StandardSample.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AlignStandardSchemaNames : DbMigration
    {
        public override void Up()
        {
            RenameTable(name: "dbo.Authors", newName: "AppAuthors");
            RenameTable(name: "dbo.Books", newName: "AppBooks");
            RenameTable(name: "dbo.AbpSettingDefinitionRecords", newName: "AbpSettingDefinitions");
            RenameColumn(table: "dbo.AppAuthors", name: "ExtraPropertiesJson", newName: "ExtraProperties");
            RenameColumn(table: "dbo.AppBooks", name: "ExtraPropertiesJson", newName: "ExtraProperties");
            RenameColumn(table: "dbo.AbpRoles", name: "ExtraPropertiesJson", newName: "ExtraProperties");
            RenameColumn(table: "dbo.AbpUsers", name: "ExtraPropertiesJson", newName: "ExtraProperties");
            AlterColumn("dbo.AppAuthors", "ShortBio", c => c.String(maxLength: 512));
        }
        
        public override void Down()
        {
            AlterColumn("dbo.AppAuthors", "ShortBio", c => c.String(maxLength: 256));
            RenameColumn(table: "dbo.AbpUsers", name: "ExtraProperties", newName: "ExtraPropertiesJson");
            RenameColumn(table: "dbo.AbpRoles", name: "ExtraProperties", newName: "ExtraPropertiesJson");
            RenameColumn(table: "dbo.AppBooks", name: "ExtraProperties", newName: "ExtraPropertiesJson");
            RenameColumn(table: "dbo.AppAuthors", name: "ExtraProperties", newName: "ExtraPropertiesJson");
            RenameTable(name: "dbo.AbpSettingDefinitions", newName: "AbpSettingDefinitionRecords");
            RenameTable(name: "dbo.AppBooks", newName: "Books");
            RenameTable(name: "dbo.AppAuthors", newName: "Authors");
        }
    }
}
