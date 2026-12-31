using System;
using Volo.Abp.Identity;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class MapperlyMappingTests
{
    [Fact]
    public void IdentityUserToIdentityUserDtoMapper_Should_Map_User_And_ExtraProperties()
    {
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var user = new IdentityUser(userId, "john", "john@example.com", tenantId)
        {
            Name = "John",
            Surname = "Doe"
        };
        user.SetIsActive(false);
        user.ExtraProperties["custom"] = "source-extra";

        var mapper = new IdentityUserToIdentityUserDtoMapper();
        var dto = mapper.Map(user);

        Assert.Equal(userId, dto.Id);
        Assert.Equal(tenantId, dto.TenantId);
        Assert.Equal("john", dto.UserName);
        Assert.Equal("John", dto.Name);
        Assert.Equal("Doe", dto.Surname);
        Assert.Equal("john@example.com", dto.Email);
        Assert.False(dto.IsActive);
        Assert.Equal(user.ConcurrencyStamp, dto.ConcurrencyStamp);

        Assert.Equal(default(DateTime), dto.CreationTime);
        Assert.Null(dto.CreatorId);
        Assert.Null(dto.LastModificationTime);
        Assert.Null(dto.LastModifierId);
        Assert.False(dto.IsDeleted);
        Assert.Null(dto.DeleterId);
        Assert.Null(dto.DeletionTime);
        Assert.Equal(0, dto.EntityVersion);
        Assert.Equal("source-extra", dto.ExtraProperties["custom"]);
    }

    [Fact]
    public void IdentityRoleToIdentityRoleDtoMapper_Should_Map_Role_And_ExtraProperties()
    {
        var roleId = Guid.NewGuid();
        var role = new IdentityRole(roleId, "editor", Guid.NewGuid())
        {
            IsDefault = true,
            IsStatic = true,
            IsPublic = true
        };
        role.ExtraProperties["custom"] = "source-extra";

        var mapper = new IdentityRoleToIdentityRoleDtoMapper();
        var dto = mapper.Map(role);

        Assert.Equal(roleId, dto.Id);
        Assert.Equal("editor", dto.Name);
        Assert.True(dto.IsDefault);
        Assert.True(dto.IsStatic);
        Assert.True(dto.IsPublic);
        Assert.Equal(role.ConcurrencyStamp, dto.ConcurrencyStamp);
        Assert.Equal(role.CreationTime, dto.CreationTime);
        Assert.Equal("source-extra", dto.ExtraProperties["custom"]);
    }
}
