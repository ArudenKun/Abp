using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Volo.Abp.AspNet.StandardParity.Tests;

public class StandardSchemaManifestTests
{
    private static readonly Regex MigrationOperationRegex = new Regex(
        @"(?s)RenameTable\(\s*name:\s*""dbo\.(?<rtFrom>[^""]+)"",\s*newName:\s*""(?:dbo\.)?(?<rtTo>[^""]+)""\s*\)" +
        @"|RenameColumn\(\s*table:\s*""dbo\.(?<rcTable>[^""]+)"",\s*name:\s*""(?<rcFrom>[^""]+)"",\s*newName:\s*""(?<rcTo>[^""]+)""\s*\)" +
        @"|CreateTable\(\s*""dbo\.(?<ctTable>[^""]+)"",\s*c => new\s*\{(?<ctCols>.*?)\}\s*\)" +
        @"|AddColumn\(\s*""dbo\.(?<acTable>[^""]+)"",\s*""(?<acCol>[^""]+)""\s*," +
        @"|DropColumn\(\s*""dbo\.(?<dcTable>[^""]+)"",\s*""(?<dcCol>[^""]+)""\s*\)" +
        @"|DropTable\(\s*""dbo\.(?<dtTable>[^""]+)""\s*\)",
        RegexOptions.Compiled
    );

    private static readonly Regex ColumnDeclarationRegex = new Regex(
        @"(?m)^\s*(?<name>[A-Za-z0-9_]+)\s*=\s*c\.",
        RegexOptions.Compiled
    );

    [Theory]
    [InlineData("samples/StandardSample/src/StandardSample.EntityFramework/Migrations")]
    [InlineData(
        "templates/Abp.AspNet.Standard.Template/src/TemplateApp.EntityFramework/Migrations"
    )]
    public void Mapped_Migrations_Should_Match_Standard_Schema_Manifest(string relativePath)
    {
        var root = FindRepositoryRoot();
        var migrationsDirectory = Path.Combine(root, relativePath);

        var tables = ApplyMigrations(migrationsDirectory);

        Assert.Equal(42, StandardSchemaManifest.Tables.Count);
        Assert.Equal(
            StandardSchemaManifest.Tables.Keys.OrderBy(name => name, StringComparer.Ordinal),
            tables.Keys.OrderBy(name => name, StringComparer.Ordinal)
        );

        foreach (var table in StandardSchemaManifest.Tables)
        {
            Assert.True(tables.ContainsKey(table.Key), $"Missing table: {table.Key}");
            Assert.Equal(
                table.Value.OrderBy(name => name, StringComparer.Ordinal),
                tables[table.Key].OrderBy(name => name, StringComparer.Ordinal)
            );
        }
    }

    private static Dictionary<string, HashSet<string>> ApplyMigrations(string directory)
    {
        var tables = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        var migrationFiles = Directory
            .GetFiles(directory, "*.cs")
            .Where(path =>
                !path.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(
                    Path.GetFileName(path),
                    "Configuration.cs",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToList();

        Assert.NotEmpty(migrationFiles);

        foreach (var file in migrationFiles)
        {
            var text = File.ReadAllText(file);
            var upStart = text.IndexOf("public override void Up()", StringComparison.Ordinal);
            var downStart = text.IndexOf("public override void Down()", StringComparison.Ordinal);
            if (upStart < 0 || downStart < 0)
            {
                continue;
            }

            var up = text.Substring(upStart, downStart - upStart);
            foreach (Match match in MigrationOperationRegex.Matches(up))
            {
                if (match.Groups["rtFrom"].Success)
                {
                    var from = match.Groups["rtFrom"].Value;
                    var to = match.Groups["rtTo"].Value;
                    Assert.True(tables.ContainsKey(from), $"Missing table {from} before rename.");
                    tables[to] = tables[from];
                    tables.Remove(from);
                }
                else if (match.Groups["rcTable"].Success)
                {
                    var table = match.Groups["rcTable"].Value;
                    var from = match.Groups["rcFrom"].Value;
                    var to = match.Groups["rcTo"].Value;
                    Assert.True(tables.ContainsKey(table), $"Missing table {table} before column rename.");
                    Assert.True(tables[table].Remove(from), $"Missing column {table}.{from} before rename.");
                    tables[table].Add(to);
                }
                else if (match.Groups["ctTable"].Success)
                {
                    var table = match.Groups["ctTable"].Value;
                    var columns = new HashSet<string>(StringComparer.Ordinal);
                    foreach (Match columnMatch in ColumnDeclarationRegex.Matches(match.Groups["ctCols"].Value))
                    {
                        columns.Add(columnMatch.Groups["name"].Value);
                    }

                    tables[table] = columns;
                }
                else if (match.Groups["acTable"].Success)
                {
                    var table = match.Groups["acTable"].Value;
                    Assert.True(tables.ContainsKey(table), $"Missing table {table} before AddColumn.");
                    tables[table].Add(match.Groups["acCol"].Value);
                }
                else if (match.Groups["dcTable"].Success)
                {
                    var table = match.Groups["dcTable"].Value;
                    Assert.True(tables.ContainsKey(table), $"Missing table {table} before DropColumn.");
                    Assert.True(
                        tables[table].Remove(match.Groups["dcCol"].Value),
                        $"Missing column {table}.{match.Groups["dcCol"].Value} before DropColumn."
                    );
                }
                else if (match.Groups["dtTable"].Success)
                {
                    var table = match.Groups["dtTable"].Value;
                    Assert.True(tables.Remove(table), $"Missing table {table} before DropTable.");
                }
            }
        }

        return tables;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Abp.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root containing Abp.slnx was not found.");
    }
}
