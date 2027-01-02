using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Volo.Abp;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.Data;
using Volo.Abp.EntityFramework;

namespace StandardSample.DbMigrator;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var options = MigratorOptions.Parse(args);
            if (options.ShowHelp)
            {
                PrintHelp();
                return 0;
            }

            var baseDirectory = AppContext.BaseDirectory;
            var environmentName = AbpAspNetHostEnvironment.GetEnvironmentName();
            var configuration = new ConfigurationBuilder()
                .SetBasePath(baseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(configuration)
                .CreateLogger();

            using var application = AbpApplicationFactory.Create<StandardSampleDbMigratorModule>(options =>
            {
                options.ApplicationName = "StandardSample";
                options.Environment = environmentName;
                options.Configuration.BasePath = baseDirectory;
                options.Configuration.EnvironmentName = environmentName;
                options.Configuration.Optional = false;

                options.Services.AddLogging(logging =>
                {
                    logging.AddSerilog(dispose: true);
                });
            });

            application.Initialize();

            var migrator = application.ServiceProvider.GetRequiredService<IAbpDbMigrator>();

            if (options.GenerateScript)
            {
                Log.Information(
                    "Generating EF6 migration script from {FromMigration} to {ToMigration}...",
                    options.FromMigration,
                    options.ToMigration ?? "latest"
                );

                var script = await migrator.GenerateScriptAsync(
                    options.FromMigration,
                    options.ToMigration
                );
                var outputPath = Path.GetFullPath(options.OutputPath!);
                var outputDirectory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                }

                File.WriteAllText(outputPath, script, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                Log.Information(
                    "SQL script saved to {OutputPath} ({Length} characters, {Size} bytes).",
                    outputPath,
                    script.Length,
                    new FileInfo(outputPath).Length
                );

                if (!options.ApplyAfterScript)
                {
                    Log.Information("DbMigrator script generation completed successfully.");
                    return 0;
                }
            }

            Log.Information("Applying EF6 database migrations...");
            await migrator.MigrateAsync();

            Log.Information("Seeding sample data...");
            var seeder = application.ServiceProvider.GetRequiredService<IDataSeeder>();
            await seeder.SeedAsync(new DataSeedContext());

            Log.Information("DbMigrator completed successfully.");
            return 0;
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "DbMigrator failed.");
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine(
            """
            Usage: StandardSample.DbMigrator [options]

            Applies EF6 migrations and seeds the sample database. With --script, generates
            the EF6 migration SQL script instead of changing the database.

            Options:
              --script, --script-only   Generate a SQL script without applying migrations or seeding
              --apply                   With --script, also apply migrations and seed after generating the script
              --output, -o <path>       SQL output file path (default: scripts/StandardSample.sql)
              --from <migration>        Source migration (default: 0, the initial empty database)
              --to <migration>          Target migration (default: latest migration)
              --help, -h                Show this help message
            """
        );
    }

    private sealed class MigratorOptions
    {
        public bool GenerateScript { get; private set; }

        public bool ApplyAfterScript { get; private set; }

        public bool ShowHelp { get; private set; }

        public string? OutputPath { get; private set; } = Path.Combine("scripts", "StandardSample.sql");

        public string FromMigration { get; private set; } = "0";

        public string? ToMigration { get; private set; }

        public static MigratorOptions Parse(string[] args)
        {
            var options = new MigratorOptions();
            var scriptOnly = false;

            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--script":
                        options.GenerateScript = true;
                        break;
                    case "--script-only":
                        options.GenerateScript = true;
                        scriptOnly = true;
                        break;
                    case "--apply":
                        options.ApplyAfterScript = true;
                        break;
                    case "--output":
                    case "-o":
                        options.OutputPath = RequireValue(args, ref i, args[i]);
                        break;
                    case "--from":
                        options.FromMigration = RequireValue(args, ref i, args[i]);
                        break;
                    case "--to":
                        options.ToMigration = RequireValue(args, ref i, args[i]);
                        break;
                    case "--help":
                    case "-h":
                        options.ShowHelp = true;
                        break;
                    default:
                        throw new ArgumentException(
                            $"Unknown argument '{args[i]}'. Use --help to see available options."
                        );
                }
            }

            if (scriptOnly && options.ApplyAfterScript)
            {
                throw new ArgumentException("--script-only cannot be combined with --apply.");
            }

            return options;
        }

        private static string RequireValue(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
            {
                throw new ArgumentException($"Option '{option}' requires a value.");
            }

            index++;
            return args[index];
        }
    }
}
