using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace Volo.Abp.Identity;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class IdentityRoleToIdentityRoleDtoMapper : MapperBase<IdentityRole, IdentityRoleDto>
{
    [MapperIgnoreTarget(nameof(IdentityRoleDto.ExtraProperties))]
    public override partial IdentityRoleDto Map(IdentityRole source);

    [MapperIgnoreTarget(nameof(IdentityRoleDto.ExtraProperties))]
    public override partial void Map(IdentityRole source, IdentityRoleDto destination);
}
