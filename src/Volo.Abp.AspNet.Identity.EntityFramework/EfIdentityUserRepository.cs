using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityUserRepository<TDbContext> :
    EfRepository<TDbContext, IdentityUser, Guid>,
    IIdentityUserRepository
    where TDbContext : DbContext
{
    public EfIdentityUserRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentityUser?> FindByNormalizedUserNameAsync(
        string normalizedUserName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            user => user.NormalizedUserName == normalizedUserName,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<IdentityUser?> FindByNormalizedEmailAsync(
        string normalizedEmail,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            user => user.NormalizedEmail == normalizedEmail,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<IdentityUser?> FindByUserNameOrEmailAsync(
        string normalizedUserNameOrEmail,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            user => user.NormalizedUserName == normalizedUserNameOrEmail ||
                    user.NormalizedEmail == normalizedUserNameOrEmail,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentityUser>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        query = ApplySorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityRole>> GetRolesAsync(
        Guid id,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var query =
            from userRole in dbContext.Set<IdentityUserRole>().AsNoTracking()
            join role in dbContext.Set<IdentityRole>().AsNoTracking()
                on userRole.RoleId equals role.Id
            where userRole.UserId == id
            select role;

        return await query.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityUser>> GetUsersInRoleAsync(
        string roleName,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedRoleName = IdentityUser.Normalize(roleName);
        var dbContext = await GetDbContextAsync(cancellationToken);
        var query =
            from user in dbContext.Set<IdentityUser>().AsNoTracking()
            join userRole in dbContext.Set<IdentityUserRole>().AsNoTracking()
                on user.Id equals userRole.UserId
            join role in dbContext.Set<IdentityRole>().AsNoTracking()
                on userRole.RoleId equals role.Id
            where role.NormalizedName == normalizedRoleName
            select user;

        return await query.ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<string?> FindUserNameByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        return await dbContext
            .Set<IdentityUser>()
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => user.UserName)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<IdentityUser> ApplyFilter(
        IQueryable<IdentityUser> query,
        string? filter
    )
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return query;
        }

        var normalizedFilter = filter!.ToUpper();
        return query.Where(user =>
            user.NormalizedUserName.Contains(normalizedFilter) ||
            user.NormalizedEmail.Contains(normalizedFilter) ||
            user.Name.ToUpper().Contains(normalizedFilter) ||
            user.Surname.ToUpper().Contains(normalizedFilter)
        );
    }

    protected virtual IQueryable<IdentityUser> ApplySorting(
        IQueryable<IdentityUser> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(user => user.UserName);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        switch (field)
        {
            case "username":
                return descending ? query.OrderByDescending(x => x.UserName) : query.OrderBy(x => x.UserName);
            case "email":
                return descending ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email);
            case "name":
                return descending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
            case "surname":
                return descending ? query.OrderByDescending(x => x.Surname) : query.OrderBy(x => x.Surname);
            case "creationtime":
                return descending ? query.OrderByDescending(x => x.CreationTime) : query.OrderBy(x => x.CreationTime);
            default:
                return query.OrderBy(user => user.UserName);
        }
    }
}
