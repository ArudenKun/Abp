using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using StandardSample.MultiTenancy;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace StandardSample.Data;

public class StandardSampleDbMigrationService : ITransientDependency
{
    public ILogger<StandardSampleDbMigrationService> Logger { get; set; }

    private readonly IDataSeeder _dataSeeder;
    private readonly IEnumerable<IStandardSampleDbSchemaMigrator> _dbSchemaMigrators;
    private readonly ITenantRepository _tenantRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public StandardSampleDbMigrationService(
        IDataSeeder dataSeeder,
        ITenantRepository tenantRepository,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        IEnumerable<IStandardSampleDbSchemaMigrator> dbSchemaMigrators
    )
    {
        _dataSeeder = dataSeeder;
        _tenantRepository = tenantRepository;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _dbSchemaMigrators = dbSchemaMigrators;
        Logger = NullLogger<StandardSampleDbMigrationService>.Instance;
    }

    public virtual async Task MigrateAsync()
    {
        Logger.LogInformation("Started database migrations...");

        await MigrateDatabaseSchemaAsync();
        await SeedDataAsync();

        Logger.LogInformation("Successfully completed host database migrations.");

        if (MultiTenancyConsts.IsEnabled)
        {
            var tenants = await GetTenantsAsync();
            var migratedDatabaseSchemas = new HashSet<string>();
            foreach (var tenant in tenants)
            {
                using (_currentTenant.Change(tenant.Id, tenant.Name))
                {
                    if (tenant.ConnectionStrings.Any())
                    {
                        var tenantConnectionStrings = tenant.ConnectionStrings
                            .Select(x => x.Value)
                            .ToList();

                        if (!migratedDatabaseSchemas.IsSupersetOf(tenantConnectionStrings))
                        {
                            await MigrateDatabaseSchemaAsync(tenant);
                            foreach (var connectionString in tenantConnectionStrings)
                            {
                                migratedDatabaseSchemas.Add(connectionString);
                            }
                        }
                    }

                    await SeedDataAsync(tenant);
                }

                Logger.LogInformation(
                    "Successfully completed {TenantName} tenant database migrations.",
                    tenant.Name
                );
            }

            Logger.LogInformation("Successfully completed all database migrations.");
        }
    }

    protected virtual async Task<List<Tenant>> GetTenantsAsync()
    {
        if (_unitOfWorkManager.Current != null)
        {
            return await _tenantRepository.GetListAsync(includeDetails: true);
        }

        using (var uow = _unitOfWorkManager.Begin(new AbpUnitOfWorkOptions()))
        {
            var tenants = await _tenantRepository.GetListAsync(includeDetails: true);
            await uow.CompleteAsync();
            return tenants;
        }
    }

    protected virtual async Task MigrateDatabaseSchemaAsync(Tenant? tenant = null)
    {
        Logger.LogInformation(
            "Migrating schema for {Database} database...",
            tenant == null ? "host" : tenant.Name + " tenant"
        );

        foreach (var migrator in _dbSchemaMigrators)
        {
            await migrator.MigrateAsync();
        }
    }

    protected virtual async Task SeedDataAsync(Tenant? tenant = null)
    {
        Logger.LogInformation(
            "Executing {Database} database seed...",
            tenant == null ? "host" : tenant.Name + " tenant"
        );

        await _dataSeeder.SeedAsync(
            new DataSeedContext(tenant?.Id)
                .WithProperty(
                    IdentityDataSeedContributor.AdminEmailPropertyName,
                    StandardSampleConsts.AdminEmailDefaultValue
                )
                .WithProperty(
                    IdentityDataSeedContributor.AdminPasswordPropertyName,
                    StandardSampleConsts.AdminPasswordDefaultValue
                )
        );
    }
}
