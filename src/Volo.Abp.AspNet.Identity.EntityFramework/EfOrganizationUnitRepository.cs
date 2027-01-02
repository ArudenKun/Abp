using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfOrganizationUnitRepository<TDbContext> :
    EfRepository<TDbContext, OrganizationUnit, Guid>,
    IOrganizationUnitRepository
    where TDbContext : DbContext
{
    public EfOrganizationUnitRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<OrganizationUnit?> FindByCodeAsync(
        string code,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            x => x.Code == code,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<OrganizationUnit> GetAsync(
        string code,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var organizationUnit = await FindByCodeAsync(code, includeDetails, cancellationToken);
        if (organizationUnit == null)
        {
            throw new EntityNotFoundException(typeof(OrganizationUnit), code);
        }

        return organizationUnit;
    }

    public virtual async Task<List<OrganizationUnit>> GetAllChildrenWithParentCodeAsync(
        string code,
        Guid? parentId = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var prefix = code + ".";
        var query = await GetQueryableAsync();
        return await query
            .Where(x =>
                x.Code.StartsWith(prefix) && (parentId == null || x.Id != parentId)
            )
            .OrderBy(x => x.Code)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OrganizationUnit>> GetChildrenAsync(
        Guid? parentId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        if (parentId == null)
        {
            query = query.Where(x => x.ParentId == null);
        }
        else
        {
            query = query.Where(x => x.ParentId == parentId);
        }

        return await query
            .OrderBy(x => x.Code)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OrganizationUnit>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplySorting(await GetQueryableAsync(), sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OrganizationUnit>> GetListAsync(
        IEnumerable<Guid> ids,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var idList = ids.Distinct().ToArray();
        if (idList.Length == 0)
        {
            return new List<OrganizationUnit>();
        }

        var query = await GetQueryableAsync();
        return await query
            .Where(x => idList.Contains(x.Id))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OrganizationUnit>> GetListByDisplayNamesAsync(
        string[] displayNames,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var names = displayNames.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
        if (names.Length == 0)
        {
            return new List<OrganizationUnit>();
        }

        var query = await GetQueryableAsync();
        return await query
            .Where(x => names.Contains(x.DisplayName))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<OrganizationUnit>> GetListByRoleIdAsync(
        Guid roleId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var query =
            from organizationUnit in dbContext.Set<OrganizationUnit>()
            join organizationUnitRole in dbContext.Set<OrganizationUnitRole>()
                on organizationUnit.Id equals organizationUnitRole.OrganizationUnitId
            where organizationUnitRole.RoleId == roleId
            select organizationUnit;
        return await query.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Guid>> GetMemberIdsAsync(
        Guid id,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        return await dbContext
            .Set<IdentityUserOrganizationUnit>()
            .Where(x => x.OrganizationUnitId == id)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityUser>> GetMembersAsync(
        OrganizationUnit organizationUnit,
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        bool includeChildren = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetMemberQueryAsync(
            organizationUnit,
            filter,
            includeChildren,
            cancellationToken
        );
        query = ApplyUserSorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> GetMembersCountAsync(
        OrganizationUnit organizationUnit,
        string? filter = null,
        bool includeChildren = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetMemberQueryAsync(
            organizationUnit,
            filter,
            includeChildren,
            cancellationToken
        );
        return await query.CountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityRole>> GetRolesAsync(
        OrganizationUnit organizationUnit,
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetRoleQueryAsync(organizationUnit.Id, cancellationToken);
        query = ApplyRoleSorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityRole>> GetRolesAsync(
        Guid[] organizationUnitIds,
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var idList = organizationUnitIds.Distinct().ToArray();
        var query =
            from role in dbContext.Set<IdentityRole>()
            join organizationUnitRole in dbContext.Set<OrganizationUnitRole>()
                on role.Id equals organizationUnitRole.RoleId
            where idList.Contains(organizationUnitRole.OrganizationUnitId)
            select role;
        query = ApplyRoleSorting(query.Distinct(), sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> GetRolesCountAsync(
        OrganizationUnit organizationUnit,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetRoleQueryAsync(organizationUnit.Id, cancellationToken);
        return await query.CountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityRole>> GetUnaddedRolesAsync(
        OrganizationUnit organizationUnit,
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetUnaddedRoleQueryAsync(
            organizationUnit.Id,
            filter,
            cancellationToken
        );
        query = ApplyRoleSorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> GetUnaddedRolesCountAsync(
        OrganizationUnit organizationUnit,
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetUnaddedRoleQueryAsync(
            organizationUnit.Id,
            filter,
            cancellationToken
        );
        return await query.CountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityUser>> GetUnaddedUsersAsync(
        OrganizationUnit organizationUnit,
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetUnaddedUserQueryAsync(
            organizationUnit.Id,
            filter,
            cancellationToken
        );
        query = ApplyUserSorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<int> GetUnaddedUsersCountAsync(
        OrganizationUnit organizationUnit,
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetUnaddedUserQueryAsync(
            organizationUnit.Id,
            filter,
            cancellationToken
        );
        return await query.CountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task RemoveAllMembersAsync(
        OrganizationUnit organizationUnit,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var items = await dbContext
            .Set<IdentityUserOrganizationUnit>()
            .Where(x => x.OrganizationUnitId == organizationUnit.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
        if (items.Count > 0)
        {
            dbContext.Set<IdentityUserOrganizationUnit>().RemoveRange(items);
        }
    }

    public virtual async Task RemoveAllRolesAsync(
        OrganizationUnit organizationUnit,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var items = await dbContext
            .Set<OrganizationUnitRole>()
            .Where(x => x.OrganizationUnitId == organizationUnit.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
        if (items.Count > 0)
        {
            dbContext.Set<OrganizationUnitRole>().RemoveRange(items);
        }
    }

    protected virtual async Task<IQueryable<IdentityUser>> GetMemberQueryAsync(
        OrganizationUnit organizationUnit,
        string? filter,
        bool includeChildren,
        CancellationToken cancellationToken
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var organizationUnitQuery = dbContext
            .Set<OrganizationUnit>()
            .Where(x => x.Id == organizationUnit.Id);
        if (includeChildren)
        {
            var prefix = organizationUnit.Code + ".";
            organizationUnitQuery = organizationUnitQuery.Where(x =>
                x.Id == organizationUnit.Id || x.Code.StartsWith(prefix)
            );
        }

        var query =
            from user in dbContext.Set<IdentityUser>()
            join userOrganizationUnit in dbContext.Set<IdentityUserOrganizationUnit>()
                on user.Id equals userOrganizationUnit.UserId
            join organizationUnitItem in organizationUnitQuery
                on userOrganizationUnit.OrganizationUnitId equals organizationUnitItem.Id
            select user;

        query = ApplyUserFilter(query.Distinct(), filter);
        return query;
    }

    protected virtual async Task<IQueryable<IdentityUser>> GetUnaddedUserQueryAsync(
        Guid organizationUnitId,
        string? filter,
        CancellationToken cancellationToken
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var query = dbContext
            .Set<IdentityUser>()
            .Where(user =>
                !dbContext
                    .Set<IdentityUserOrganizationUnit>()
                    .Any(x =>
                        x.UserId == user.Id && x.OrganizationUnitId == organizationUnitId
                    )
            );
        return ApplyUserFilter(query, filter);
    }

    protected virtual async Task<IQueryable<IdentityRole>> GetRoleQueryAsync(
        Guid organizationUnitId,
        CancellationToken cancellationToken
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var query =
            from role in dbContext.Set<IdentityRole>()
            join organizationUnitRole in dbContext.Set<OrganizationUnitRole>()
                on role.Id equals organizationUnitRole.RoleId
            where organizationUnitRole.OrganizationUnitId == organizationUnitId
            select role;
        return query.Distinct();
    }

    protected virtual async Task<IQueryable<IdentityRole>> GetUnaddedRoleQueryAsync(
        Guid organizationUnitId,
        string? filter,
        CancellationToken cancellationToken
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var query = dbContext
            .Set<IdentityRole>()
            .Where(role =>
                !dbContext
                    .Set<OrganizationUnitRole>()
                    .Any(x =>
                        x.RoleId == role.Id && x.OrganizationUnitId == organizationUnitId
                    )
            );
        if (!string.IsNullOrWhiteSpace(filter))
        {
            var normalizedFilter = filter!.ToUpper();
            query = query.Where(x => x.NormalizedName.Contains(normalizedFilter));
        }

        return query;
    }

    protected virtual IQueryable<IdentityUser> ApplyUserFilter(
        IQueryable<IdentityUser> query,
        string? filter
    )
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return query;
        }

        var normalizedFilter = filter!.ToUpper();
        return query.Where(x =>
            x.NormalizedUserName.Contains(normalizedFilter) ||
            x.NormalizedEmail.Contains(normalizedFilter) ||
            x.Name.ToUpper().Contains(normalizedFilter) ||
            x.Surname.ToUpper().Contains(normalizedFilter)
        );
    }

    protected virtual IQueryable<IdentityUser> ApplyUserSorting(
        IQueryable<IdentityUser> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(x => x.UserName);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);
        switch (field)
        {
            case "email":
                return descending ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email);
            case "name":
                return descending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
            case "creationtime":
                return descending
                    ? query.OrderByDescending(x => x.CreationTime)
                    : query.OrderBy(x => x.CreationTime);
            default:
                return descending
                    ? query.OrderByDescending(x => x.UserName)
                    : query.OrderBy(x => x.UserName);
        }
    }

    protected virtual IQueryable<IdentityRole> ApplyRoleSorting(
        IQueryable<IdentityRole> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(x => x.Name);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);
        if (field == "name")
        {
            return descending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
        }

        return query.OrderBy(x => x.Name);
    }

    protected virtual IQueryable<OrganizationUnit> ApplySorting(
        IQueryable<OrganizationUnit> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(x => x.Code);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);
        switch (field)
        {
            case "displayname":
                return descending
                    ? query.OrderByDescending(x => x.DisplayName)
                    : query.OrderBy(x => x.DisplayName);
            case "creationtime":
                return descending
                    ? query.OrderByDescending(x => x.CreationTime)
                    : query.OrderBy(x => x.CreationTime);
            default:
                return descending ? query.OrderByDescending(x => x.Code) : query.OrderBy(x => x.Code);
        }
    }
}
