using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace Volo.Abp.Identity;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class IdentityUserToIdentityUserDtoMapper : MapperBase<IdentityUser, IdentityUserDto>
{
    [MapperIgnoreTarget(nameof(IdentityUserDto.ExtraProperties))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.CreationTime))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.CreatorId))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.LastModificationTime))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.LastModifierId))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.IsDeleted))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.DeleterId))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.DeletionTime))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.EntityVersion))]
    public override partial IdentityUserDto Map(IdentityUser source);

    [MapperIgnoreTarget(nameof(IdentityUserDto.ExtraProperties))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.CreationTime))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.CreatorId))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.LastModificationTime))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.LastModifierId))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.IsDeleted))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.DeleterId))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.DeletionTime))]
    [MapperIgnoreTarget(nameof(IdentityUserDto.EntityVersion))]
    public override partial void Map(IdentityUser source, IdentityUserDto destination);
}
