using System.Collections.Generic;
using Volo.Abp.Data;
using Volo.Abp.Mapperly;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.TenantManagement;

public class TenantToTenantConfigurationMapper :
    MapperBase<Tenant, TenantConfiguration>
{
    public override TenantConfiguration Map(Tenant source)
    {
        if (source == null)
        {
            return null!;
        }

        var destination = new TenantConfiguration();
        Map(source, destination);
        return destination;
    }

    public override void Map(Tenant source, TenantConfiguration destination)
    {
        if (source == null || destination == null)
        {
            return;
        }

        destination.Id = source.Id;
        if (source.Name != null)
        {
            destination.Name = source.Name;
        }

        if (source.NormalizedName != null)
        {
            destination.NormalizedName = source.NormalizedName;
        }

        destination.ConnectionStrings = MapConnectionStrings(source.ConnectionStrings);
    }

    protected virtual ConnectionStrings MapConnectionStrings(
        List<TenantConnectionString>? connectionStrings
    )
    {
        var result = new ConnectionStrings();
        if (connectionStrings == null)
        {
            return result;
        }

        foreach (var connectionString in connectionStrings)
        {
            result[connectionString.Name] = connectionString.Value;
        }

        return result;
    }
}
